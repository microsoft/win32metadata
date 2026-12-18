const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');
const crypto = require('node:crypto');
const { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } = require('node:fs');
const { tmpdir } = require('node:os');
const path = require('node:path');
const { test } = require('node:test');

const workflow = readFileSync(path.join(__dirname, '..', 'workflows', 'pr-api-diff-comment.yml'), 'utf8')
  .replace(/\r\n/g, '\n');
const validationWorkflow = readFileSync(path.join(__dirname, '..', 'workflows', 'pr-validation.yml'), 'utf8')
  .replace(/\r\n/g, '\n');
const steps = workflowSteps(workflow);
const validationSteps = workflowSteps(validationWorkflow);
const AsyncFunction = Object.getPrototypeOf(async function () {}).constructor;

function workflowSteps(source) {
  return new Map(source.split(/^      - name: /m).slice(1).map(block => {
    const endOfName = block.indexOf('\n');
    return [block.slice(0, endOfName), block.slice(endOfName + 1)];
  }));
}

function script(name, source = steps) {
  const step = source.get(name);
  assert.ok(step, `Missing workflow step: ${name}`);
  const marker = '          script: |\n';
  const start = step.indexOf(marker);
  assert.notEqual(start, -1, `Missing inline script: ${name}`);
  return new AsyncFunction('github', 'context', 'core', 'require',
    step.slice(start + marker.length).split(/\n(?= {0,11}\S)/)[0].replace(/^ {12}/gm, ''));
}

const checkArtifact = script('Check API diff artifact');
const postComment = script('Post API diff comment');
const downloadBaseline = script('Download baseline winmd from target branch', validationSteps);
const oversizedPatch = [
  'diff --git a/bin/baseline.apidump.cs b/bin/current.apidump.cs',
  '--- a/bin/baseline.apidump.cs',
  '+++ b/bin/current.apidump.cs',
  '@@ -1,4000 +1,8000 @@',
  ...Array.from({ length: 4000 }, (_, index) => `-public const int OldValue${index} = ${index};`),
  ...Array.from({ length: 8000 }, (_, index) => `+public const int NewValue${index} = ${index};`)
].join('\r\n') + '\r\n';

function fixture(documentationOnly = false) {
  return {
    run: {
      id: 38792701013,
      run_attempt: 1,
      head_sha: 'f13cd4266f5e89a019643a89488769d57ce1a090',
      head_branch: 'documentation',
      head_repository: { owner: { login: 'contributor' } },
      html_url: 'https://github.com/microsoft/win32metadata/actions/runs/38792701013'
    },
    artifacts: documentationOnly ? [] : [{
      id: 123,
      name: 'api-diff',
      expired: false,
      created_at: '2026-10-15T19:18:11Z'
    }],
    jobs: [{
      name: 'Build, test, package',
      run_id: 38792701013,
      run_attempt: 1,
      head_sha: 'f13cd4266f5e89a019643a89488769d57ce1a090',
      status: 'completed',
      conclusion: 'success',
      started_at: '2026-10-15T19:18:06Z',
      completed_at: '2026-10-15T19:18:13Z',
      steps: [
        { name: 'Documentation-only change', status: 'completed', conclusion: documentationOnly ? 'success' : 'skipped' },
        { name: 'Generate API surface diff', status: 'completed', conclusion: documentationOnly ? 'skipped' : 'success' },
        { name: 'Upload API diff', status: 'completed', conclusion: documentationOnly ? 'skipped' : 'success' }
      ]
    }],
    patch: '+added\n-removed\n',
    existingComments: []
  };
}

async function runWorkflow(data) {
  const outputs = {};
  const downloads = [];
  const comments = [];
  const requests = [];
  const actions = {
    listWorkflowRunArtifacts() {},
    listJobsForWorkflowRunAttempt() {}
  };
  const pulls = { list() {} };
  const issues = {
    listComments() {},
    async createComment(comment) { comments.push({ action: 'create', ...comment }); },
    async updateComment(comment) { comments.push({ action: 'update', ...comment }); }
  };
  const repo = { owner: 'microsoft', repo: 'win32metadata' };
  const github = {
    rest: { actions, pulls, issues },
    async paginate(method, parameters) {
      requests.push({ method, parameters });
      if (method === actions.listWorkflowRunArtifacts) {
        assert.deepEqual(parameters, { ...repo, run_id: data.run.id, per_page: 100 });
        if (data.artifactsError) throw data.artifactsError;
        return data.artifacts;
      }
      if (method === actions.listJobsForWorkflowRunAttempt) {
        assert.deepEqual(parameters, {
          ...repo, run_id: data.run.id, attempt_number: data.run.run_attempt, per_page: 100
        });
        if (data.jobsError) throw data.jobsError;
        return data.jobs;
      }
      if (method === pulls.list) {
        assert.deepEqual(parameters, {
          ...repo, state: 'all', head: 'contributor:documentation', per_page: 100
        });
        return [{ number: 42, head: { sha: data.run.head_sha } }];
      }
      assert.equal(method, issues.listComments);
      assert.deepEqual(parameters, { ...repo, issue_number: 42, per_page: 100 });
      return data.existingComments;
    }
  };
  const context = { repo, serverUrl: 'https://github.com', payload: { workflow_run: data.run } };
  const core = {
    setOutput(name, value) { outputs[name] = value; },
    info() {},
    setFailed(message) { throw new Error(message); }
  };
  const loadModule = name => {
    if (name === 'path') return path;
    assert.equal(name, 'fs');
    return {
      existsSync(file) {
        if (file === path.join('artifact', 'baseline-source.txt')) return data.source !== undefined;
        assert.equal(file, path.join('artifact', 'api-diff.patch'));
        return data.patch !== undefined;
      },
      readFileSync(file, encoding) {
        if (file === path.join('artifact', 'baseline-source.txt')) return data.source;
        assert.equal(file, path.join('artifact', 'api-diff.patch'));
        assert.equal(encoding, 'utf8');
        return data.patch;
      }
    };
  };

  await checkArtifact(github, context, core, loadModule);
  if (outputs.available === 'true') {
    downloads.push('api-diff');
    await postComment(github, context, core, loadModule);
  }
  return { outputs, downloads, comments, requests };
}

test('download and comment both require the preflight output', () => {
  for (const name of ['Download API diff artifact', 'Post API diff comment']) {
    assert.match(steps.get(name), /^        if: steps\.artifact\.outputs\.available == 'true'$/m);
  }
  const download = steps.get('Download API diff artifact');
  assert.match(download, /^          name: api-diff$/m);
  assert.match(download, /^          path: artifact$/m);
  assert.match(download, /^          github-token: \$\{\{ secrets\.GITHUB_TOKEN \}\}$/m);
  assert.match(download, /^          run-id: \$\{\{ github\.event\.workflow_run\.id \}\}$/m);
  assert.doesNotMatch(workflow, /uses: actions\/checkout/);
});

test('the job identified by the main-branch commenter owns the diff and docs-only steps', () => {
  const producer = fixture().jobs[0];
  const jobs = validationWorkflow.split(/^  [\w-]+:\n/m)
    .filter(job => job.includes(`    name: '${producer.name}'\n`));
  assert.equal(jobs.length, 1);
  const producerSteps = workflowSteps(jobs[0]);
  for (const { name } of producer.steps) {
    assert.ok(producerSteps.has(name), `Missing producer step: ${name}`);
  }
});

test('only changes outside docs need a build; SDK inputs also need patch tests', async () => {
  const filter = script('Check changed paths', validationSteps);
  for (const [file, changedFiles, build, sdk] of [
    [{ filename: 'docs/faq.md' }, 1, false, false],
    [{ filename: 'sources/Program.cs' }, 1, true, false],
    [{ filename: 'generation/WinSDK/patches/new.patch' }, 1, true, true],
    [{ filename: 'generation/WinSDK/Windows.Win32.proj' }, 1, true, true],
    [{ filename: 'generation/WinSDK/RecompiledIdlHeaders/shared/windef.h' }, 1, true, true],
    [{ filename: 'generation/WinSDK/RecompiledIdlHeaders/um/dxgi.idl' }, 1, true, true],
    [{ filename: 'docs/old.txt', status: 'renamed', previous_filename: 'scripts/UpdateSDK.ps1' }, 1, true, true],
    [{ filename: 'apidocs/readme.md' }, 3001, true, true]
  ]) {
    const outputs = {};
    const github = { rest: { pulls: {} }, paginate: async () => [file] };
    const context = { eventName: 'pull_request', repo: {}, payload: { pull_request: { changed_files: changedFiles } } };
    const core = {
      setOutput(name, value) { outputs[name] = value; },
      summary: { addHeading() { return this; }, addRaw() { return this; }, write() {} }
    };
    await filter(github, context, core);
    assert.deepEqual(outputs, { build_needed: String(build), sdk_patches_needed: String(sdk) }, file.filename);
  }
});

test('both winmds reach comparison and future baselines, and both uploads include the patch', () => {
  const buildUpload = validationSteps.get('Retain emitted winmd for comparison');
  assert.match(buildUpload, /^          name: build-winmd$/m);
  assert.match(validationSteps.get('Download emitted winmd'), /^          name: build-winmd\n          path: bin$/m);
  const upload = validationSteps.get('Upload API diff');
  assert.match(upload, /^          name: api-diff$/m);
  assert.match(upload, /^          path: \|\n            bin\/api-diff\.patch\n            bin\/baseline-source\.txt$/m);
  const winmdUpload = validationSteps.get('Upload winmd and API dump');
  assert.match(winmdUpload, /^          name: winmd$/m);
  for (const file of ['Windows.Win32.winmd', 'Microsoft.Direct3D.D3D12.winmd']) {
    assert.ok(buildUpload.includes(`            bin/${file}\n`));
    assert.ok(winmdUpload.includes(`            bin/${file}\n`));
  }
  for (const file of ['current.apidump.cs', 'baseline.apidump.cs', 'api-diff.patch']) {
    assert.ok(winmdUpload.includes(`            bin/${file}\n`));
  }
});

const base = { ref: 'feature', sha: 'a'.repeat(40), repo: { id: 123 } };
const build = { conclusion: 'success', head_repository: base.repo, run_started_at: '2026-10-15T19:18:06Z' };
const parent = {
  ...build, id: 11, event: 'pull_request', head_branch: base.ref,
  head_sha: base.sha, pull_requests: [{ number: 41, head: base }]
};
const main = { ...build, id: 12, event: 'push', head_branch: 'main', head_sha: 'b'.repeat(40) };

async function compareWith(runs, target = base) {
  const requests = [], downloads = [], warnings = [];
  let source;
  const github = { rest: { actions: {
    async listWorkflowRuns({ event, branch, head_sha, status }) {
      assert.equal(status, 'success');
      requests.push([event, branch, head_sha]);
      return { data: { workflow_runs: runs.filter(run => run.event === event && run.head_branch === branch &&
        (!head_sha || run.head_sha === head_sha)) } };
    },
    async listWorkflowRunArtifacts({ run_id }) {
      const run = runs.find(run => run.id === run_id);
      const artifact = {
        name: 'winmd', id: run.id, expired: false, created_at: '2026-10-15T19:18:11Z',
        workflow_run: { id: run.id, head_sha: run.head_sha },
        digest: `sha256:${crypto.createHash('sha256').update('zip').digest('hex')}`,
        ...run.artifact
      };
      return { data: { artifacts: Array(run.copies ?? 1).fill(artifact) } };
    },
    async downloadArtifact({ artifact_id }) {
      downloads.push(artifact_id);
      return { data: Buffer.from('zip') };
    }
  } } };
  const fs = {
    mkdirSync() {}, unlinkSync() {}, rmSync() {},
    statSync() { return { size: 1, isFile: () => true }; },
    writeFileSync(file, content) {
      if (file === 'bin/baseline-source.txt') source = content;
    }
  };
  const modules = { fs, path, crypto, child_process: { execSync() {} } };
  await downloadBaseline(github, { payload: { pull_request: { base: target } } },
    { info() {}, warning(message) { warnings.push(message); } }, name => modules[name]);
  return { source, requests, downloads, warnings };
}

test('a stacked PR compares against its exact parent PR and labels the comment with that build', async () => {
  const result = await compareWith([main, parent]);
  assert.deepEqual(result.requests, [['pull_request', base.ref, base.sha]]);
  assert.deepEqual(result.downloads, [parent.id]);
  const { comments } = await runWorkflow({ ...fixture(), source: result.source });
  assert.ok(comments[0].body.includes('vs parent PR #41 at [aaaaaaaa](https://github.com/microsoft/win32metadata/actions/runs/11)'));
});

test('a main target prefers its exact push even if main has advanced', async () => {
  const result = await compareWith([main, { ...main, id: 13, head_sha: base.sha }], { ...base, ref: 'main' });
  assert.deepEqual(result.downloads, [13]);
  assert.deepEqual(result.requests, [['push', 'main', base.sha]]);
});

test('only a successful same-repository parent build with a matching artifact can replace main', async () => {
  for (const invalid of [
    { head_sha: main.head_sha }, { head_repository: { id: 456 } }, { pull_requests: [] }, { conclusion: 'failure' },
    { pull_requests: [{ number: 41, head: { ...base, sha: main.head_sha } }] },
    { copies: 0 }, { copies: 2 }, { artifact: { expired: true } },
    { artifact: { workflow_run: { id: parent.id, head_sha: main.head_sha } } },
    { artifact: { created_at: '2026-10-14T19:18:11Z' } }
  ]) {
    const result = await compareWith([{ ...parent, ...invalid }, main]);
    assert.deepEqual(result.downloads, [main.id]);
    assert.deepEqual(result.requests[1], ['push', 'main', undefined]);
    const { comments } = await runWorkflow({ ...fixture(), patch: '', source: result.source });
    assert.match(comments[0].body, /No API differences vs main at \[bbbbbbbb\]/);
  }
});

test('a corrupt parent download falls back to the latest main build with an artifact', async () => {
  const result = await compareWith([{ ...parent, artifact: { digest: 'invalid' } }, { ...main, id: 13, copies: 0 }, main]);
  assert.deepEqual(result.downloads, [parent.id, main.id]);
  assert.match(result.source, /^main at b/);
});

test('NuGet is the last resort and the comment identifies the package version', async () => {
  const result = await compareWith([{ ...main, artifact: { expired: true } }]);
  assert.deepEqual(result.downloads, []);
  assert.match(result.warnings.at(-1), /released package/);
  const source = 'NuGet Microsoft.Windows.SDK.Win32Metadata 71.0.45-preview\r\n';
  const { comments } = await runWorkflow({ ...fixture(), source });
  assert.ok(comments[0].body.includes(`vs ${source.trim()}`));
});

test('the commenter rejects unrecognized baseline text from a PR artifact', async () => {
  await assert.rejects(runWorkflow({ ...fixture(), source: 'main\n@someone' }), /Invalid API diff baseline/);
});

for (const [name, patch, expectedOutputs] of [
  ['an oversized diff', oversizedPatch, { has_diff: 'true', additions: '8000', deletions: '4000' }],
  ['an empty diff', '', { has_diff: 'false' }]
]) {
  test(`the producer preserves ${name} byte-for-byte`, () => {
    const directory = mkdtempSync(path.join(tmpdir(), 'win32metadata-api-diff-'));
    try {
      const baselineDirectory = path.join(directory, 'bin', 'baseline-artifact');
      mkdirSync(baselineDirectory, { recursive: true });
      for (const file of ['Windows.Win32.winmd', 'Microsoft.Direct3D.D3D12.winmd']) {
        writeFileSync(path.join(baselineDirectory, file), 'baseline fixture');
        writeFileSync(path.join(directory, 'bin', file), 'candidate fixture');
      }
      writeFileSync(path.join(directory, 'bin', 'baseline-source.txt'), 'fixture target commit');
      writeFileSync(path.join(directory, 'expected.patch'), patch);
      const outputFile = path.join(directory, 'step-output.txt');
      const step = validationSteps.get('Generate API surface diff');
      const marker = '        run: |\n';
      const start = step.indexOf(marker);
      assert.notEqual(start, -1, 'Missing inline diff producer');
      const producer = step.slice(start + marker.length).replace(/^ {10}/gm, '');
      const commands = String.raw`
        function dotnet {
          $inputWinmd = $args[([Array]::IndexOf($args, '--winmd') + 1)]
          if ($args -notcontains '--includeReferencedWinmds' -or
              !(Test-Path (Join-Path (Split-Path $inputWinmd) 'Microsoft.Direct3D.D3D12.winmd'))) {
            throw 'API dump must include the referenced D3D12 winmd'
          }
          $output = $args[([Array]::IndexOf($args, '--output') + 1)]
          'fixture API dump' | Set-Content $output
          $global:LASTEXITCODE = 0
        }
        function cmd {
          if ($args.Count -ne 2 -or $args[0] -ne '/c' -or
              $args[1] -ne 'git diff --no-index --unified=3 bin\baseline.apidump.cs bin\current.apidump.cs > bin\api-diff.patch 2>&1') {
            throw 'Unexpected diff command'
          }
          Copy-Item -LiteralPath expected.patch -Destination bin\api-diff.patch
          $global:LASTEXITCODE = ${patch.length === 0 ? 0 : 1}
        }
      `;
      execFileSync('pwsh', ['-NoLogo', '-NoProfile', '-NonInteractive', '-Command', commands + producer], {
        cwd: directory,
        env: { ...process.env, GITHUB_OUTPUT: outputFile, GITHUB_STEP_SUMMARY: '' },
        windowsHide: true
      });
      const actual = readFileSync(path.join(directory, 'bin', 'api-diff.patch'));
      assert.ok(actual.equals(Buffer.from(patch)), `Patch changed: expected ${Buffer.byteLength(patch)} bytes, got ${actual.length}`);
      const inputs = readFileSync(path.join(directory, 'bin', 'comparison-inputs.txt'), 'utf8');
      for (const label of ['Baseline', 'Candidate', 'Baseline D3D12', 'Candidate D3D12']) {
        assert.match(inputs, new RegExp(`^${label} SHA256: [0-9a-f]{64}$`, 'im'));
      }
      const outputs = Object.fromEntries(readFileSync(outputFile, 'utf8').trim().split(/\r?\n/).map(line => line.split('=')));
      assert.deepEqual(outputs, expectedOutputs);
    } finally {
      rmSync(directory, { recursive: true, force: true });
    }
  });
}

test('recorded documentation-only execution skips the download and comment', async () => {
  const result = await runWorkflow(fixture(true));
  assert.deepEqual(result.outputs, { available: 'false' });
  assert.deepEqual(result.downloads, []);
  assert.deepEqual(result.comments, []);
  assert.equal(result.requests.length, 2);
});

test('a current build artifact downloads and posts the actual diff', async () => {
  const result = await runWorkflow(fixture());
  assert.deepEqual(result.outputs, { available: 'true' });
  assert.deepEqual(result.downloads, ['api-diff']);
  assert.equal(result.comments.length, 1);
  assert.equal(result.comments[0].action, 'create');
  assert.equal(result.comments[0].issue_number, 42);
  assert.match(result.comments[0].body, /\+1 additions \/ -1 deletions/);
  assert.match(result.comments[0].body, /\+added\n-removed/);
  assert.doesNotMatch(result.comments[0].body, /Diff truncated/);
});

test('an oversized diff retains full statistics and links to the complete artifact', async () => {
  const data = fixture();
  data.patch = oversizedPatch;
  const result = await runWorkflow(data);
  const body = result.comments[0].body;
  assert.match(body, /\+8000 additions \/ -4000 deletions/);
  assert.ok(body.includes('Diff truncated'));
  assert.ok(body.includes(`[api-diff artifact](${data.run.html_url}#artifacts)`));
  assert.ok(body.length <= 65536, `Comment is ${body.length} characters`);
  assert.ok(!body.includes('+public const int NewValue7999 = 7999;'));
  assert.equal(data.patch, oversizedPatch);
});

for (const [name, patch] of [
  ['wrapper and truncation notice', '+' + 'x'.repeat(65500)],
  ['long Markdown fences', '+' + '`'.repeat(34000) + '\n'],
  ['many backtick runs', '+`value`\n'.repeat(70000)]
]) {
  test(`the complete comment fits the limit including ${name}`, async () => {
    const data = fixture();
    data.patch = patch;
    const result = await runWorkflow(data);
    const body = result.comments[0].body;
    assert.ok(body.length <= 65536, `Comment is ${body.length} characters`);
    assert.ok(body.includes('Diff truncated'));
    assert.ok(body.startsWith('<!-- win32metadata-api-diff -->'));
    assert.match(body, /<\/details>\n/);
    assert.ok(body.endsWith('> This comment is automatically updated on each push.'));
  });
}

test('backticks in an untruncated diff remain inside its Markdown fence', async () => {
  const data = fixture();
  data.patch = '+```embedded fence```\n';
  const result = await runWorkflow(data);
  assert.ok(result.comments[0].body.includes('````diff\n' + data.patch + '\n````'));
  assert.doesNotMatch(result.comments[0].body, /Diff truncated/);
});

test('an empty actual patch still posts no API differences', async () => {
  const data = fixture();
  data.patch = ' \r\n';
  const result = await runWorkflow(data);
  assert.deepEqual(result.downloads, ['api-diff']);
  assert.equal(result.comments.length, 1);
  assert.match(result.comments[0].body, /No API differences vs the baseline/);
});

test('an existing API diff comment is still updated', async () => {
  const data = fixture();
  data.existingComments = [{ id: 456, body: '<!-- win32metadata-api-diff --> old diff' }];
  const result = await runWorkflow(data);
  assert.equal(result.comments.length, 1);
  assert.equal(result.comments[0].action, 'update');
  assert.equal(result.comments[0].comment_id, 456);
});

test('a later attempt uses its own producer evidence', async () => {
  const data = fixture(true);
  data.run.run_attempt = 2;
  data.jobs[0].run_attempt = 2;
  const result = await runWorkflow(data);
  assert.deepEqual(result.outputs, { available: 'false' });
  assert.deepEqual(result.comments, []);
});

const failures = [
  ['a real build missing its artifact', false, data => { data.artifacts = []; }, /not a confirmed documentation-only build/],
  ['an expired artifact', false, data => { data.artifacts[0].expired = true; }, /expired/],
  ['missing artifact expiration metadata', false, data => { delete data.artifacts[0].expired; }, /expiration status/],
  ['duplicate named artifacts', false, data => { data.artifacts.push({ ...data.artifacts[0], id: 124 }); }, /at most one api-diff artifact/],
  ['an expired artifact despite docs-only steps', true, data => { data.artifacts = [{ name: 'api-diff', expired: true }]; }, /expired/],
  ['a missing build job', true, data => { data.jobs = []; }, /Expected one build job/],
  ['ambiguous build jobs', true, data => { data.jobs.push(structuredClone(data.jobs[0])); }, /Expected one build job/],
  ['a renamed producer job', true, data => { data.jobs[0].name = 'Unexpected producer'; }, /Expected one build job/],
  ['a mismatched producer run', true, data => { data.jobs[0].run_id++; }, /mismatched execution metadata/],
  ['a mismatched producer attempt', true, data => { data.run.run_attempt = 2; }, /mismatched execution metadata/],
  ['a mismatched producer head', true, data => { data.jobs[0].head_sha = 'another-head'; }, /mismatched execution metadata/],
  ['an incomplete producer job', true, data => { data.jobs[0].status = 'in_progress'; }, /incomplete or mismatched/],
  ['an unsuccessful producer job', true, data => { data.jobs[0].conclusion = 'failure'; }, /incomplete or mismatched/],
  ['missing producer steps', true, data => { delete data.jobs[0].steps; }, /incomplete or mismatched/],
  ['a missing docs-only step', true, data => { data.jobs[0].steps.shift(); }, /not a confirmed documentation-only build/],
  ['ambiguous docs-only steps', true, data => { data.jobs[0].steps.push({ ...data.jobs[0].steps[0] }); }, /not a confirmed documentation-only build/],
  ['an incomplete docs-only step', true, data => { data.jobs[0].steps[0].status = 'in_progress'; }, /not a confirmed documentation-only build/],
  ['an unsuccessful docs-only step', true, data => { data.jobs[0].steps[0].conclusion = 'failure'; }, /not a confirmed documentation-only build/],
  ['missing generation evidence', true, data => { data.jobs[0].steps.splice(1, 1); }, /not a confirmed documentation-only build/],
  ['diff generation that was not skipped', true, data => { data.jobs[0].steps[1].conclusion = 'success'; }, /not a confirmed documentation-only build/],
  ['an upload that was not skipped', true, data => { data.jobs[0].steps[2].conclusion = 'success'; }, /not a confirmed documentation-only build/],
  ['an artifact with docs-only producer steps', true, data => { data.artifacts = fixture().artifacts; }, /expected producer steps/],
  ['a previous attempt artifact', false, data => {
    data.run.run_attempt = 2;
    data.jobs[0].run_attempt = 2;
    data.jobs[0].started_at = '2026-10-15T20:00:00Z';
    data.jobs[0].completed_at = '2026-10-15T20:01:00Z';
  }, /not created during the triggering build attempt/],
  ['a later attempt artifact', false, data => { data.artifacts[0].created_at = '2026-10-15T20:00:00Z'; }, /not created during the triggering build attempt/],
  ['an invalid artifact timestamp', false, data => { data.artifacts[0].created_at = 'invalid'; }, /not created during the triggering build attempt/],
  ['a missing build timestamp', false, data => { delete data.jobs[0].started_at; }, /not created during the triggering build attempt/],
  ['a missing run attempt', true, data => { delete data.run.run_attempt; }, /missing its ID, attempt, or head SHA/],
  ['an artifact API failure', true, data => { data.artifactsError = new Error('artifacts API unavailable'); }, /artifacts API unavailable/],
  ['a jobs API failure', true, data => { data.jobsError = new Error('jobs API unavailable'); }, /jobs API unavailable/],
  ['a downloaded artifact missing the patch', false, data => { delete data.patch; }, /API diff artifact is missing/]
];

for (const [name, documentationOnly, change, message] of failures) {
  test(`rejects ${name}`, async () => {
    const data = fixture(documentationOnly);
    change(data);
    await assert.rejects(runWorkflow(data), message);
  });
}
