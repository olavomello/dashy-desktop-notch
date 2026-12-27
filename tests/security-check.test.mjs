import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { cpSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { checkRange, checkStaged, commitDir, scanLine, stagesToo, scanTracked } from '../scripts/security-check.mjs';

// Built from pieces, so this file never holds a text that matches the rules.
const FAKE = 'GOCSPX' + '-' + 'a'.repeat(28);

function withRepo(run) {
  const dir = mkdtempSync(join(tmpdir(), 'security-check-'));
  const git = (...args) => execFileSync('git', ['-C', dir, '-c', 'user.name=t', '-c', 'user.email=t@t.invalid', '-c', 'core.autocrlf=false', ...args], { encoding: 'utf8' }).trim();
  const commit = (file, text) => {
    writeFileSync(join(dir, file), text);
    git('add', '-f', '.');
    git('commit', '-qm', 'x');
    return git('rev-parse', 'HEAD');
  };
  try { git('init', '-q'); run(dir, commit, git); } finally { rmSync(dir, { recursive: true, force: true }); }
}

test('finds Google secrets and never returns their value', () => {
  const lines = [FAKE, '1/' + '/0' + 'b'.repeat(40), 'https://calendar.google.com/calendar/ical/a%40b/' + 'private-' + '0'.repeat(32) + '/basic.ics'];
  for (const line of lines) {
    const found = scanLine(line);
    assert.equal(found.length, 1);
    assert.ok(!JSON.stringify(found).includes(line));
  }
});

test('finds a secret that a later commit of the range removed', () => withRepo((dir, commit) => {
  const base = commit('a.txt', 'start\n');
  commit('a.txt', `start\n${FAKE}\n`);
  const head = commit('a.txt', 'start\n');
  assert.deepEqual(scanTracked(dir), []);
  assert.deepEqual(checkRange(dir, `${base}..${head}`).map((f) => [f.file, f.line, f.rule]), [['a.txt', 2, 'google-client-secret']]);
}));

test('finds a removed secret in files marked as binary and in lines that look like a diff header', () => withRepo((dir, commit, git) => {
  const base = commit('.gitattributes', '* -diff\n');
  writeFileSync(join(dir, 'a.txt'), `++ ${FAKE}\n`);
  git('add', '.');
  assert.deepEqual(checkStaged(dir).findings.map((f) => [f.file, f.line]), [['a.txt', 1]]);
  commit('a.txt', `++ ${FAKE}\n`);
  const head = commit('a.txt', 'clean\n');
  assert.deepEqual(checkRange(dir, `${base}..${head}`).map((f) => [f.file, f.line]), [['a.txt', 1]]);
}));

test('finds a removed secret that was added by a merge commit', () => withRepo((dir, commit, git) => {
  const base = commit('a.txt', 'start\n');
  git('checkout', '-qb', 'side');
  commit('b.txt', 'side\n');
  git('checkout', '-q', '-');
  commit('c.txt', 'trunk\n');
  git('merge', '-q', '--no-commit', 'side');
  commit('a.txt', `${FAKE}\n`);
  const head = commit('a.txt', 'start\n');
  const found = checkRange(dir, `${base}..${head}`);
  assert.ok(found.length > 0 && found.every((f) => f.file === 'a.txt'));
}));

test('the git hook stops a commit with a secret, also with -a, and lets a clean one through', () => withRepo((dir, commit, git) => {
  commit('a.txt', 'start\n');
  cpSync(new URL('../scripts/security-check.mjs', import.meta.url), join(dir, 'scripts/security-check.mjs'));
  cpSync(new URL('../scripts/git-hooks', import.meta.url), join(dir, 'scripts/git-hooks'), { recursive: true });
  git('config', 'core.hooksPath', 'scripts/git-hooks');
  writeFileSync(join(dir, 'a.txt'), `${FAKE}\n`);
  assert.throws(() => execFileSync('git', ['-C', dir, '-c', 'user.name=t', '-c', 'user.email=t@t.invalid', 'commit', '-qam', 'x'], { stdio: 'pipe' }));
  commit('a.txt', 'clean\n');
}));

test('recognises commands that stage and commit at once', () => {
  for (const c of ['git add -A && git commit -m x', 'git commit -am x', 'git commit --all -m x', 'git -C D:/x commit -a']) assert.ok(stagesToo(c), c);
  for (const c of ['git commit -m "add -a flag"', 'git commit --amend', 'git commit --author=x -m y', 'git status && git commit -m "git add docs"']) assert.ok(!stagesToo(c), c);
});

test('reads the folder of a commit made with an absolute path', () => {
  const dir = mkdtempSync(join(tmpdir(), 'security-check-'));
  try { assert.equal(commitDir(`git -C ${dir.replaceAll('\\', '/')} commit -m x`, process.cwd()), dir); } finally { rmSync(dir, { recursive: true }); }
});

test('stays fast on long lines', () => {
  const started = Date.now();
  scanLine('a.'.repeat(100_000));
  assert.ok(Date.now() - started < 2000);
});

test('finds secret files by name', () => withRepo((dir, commit) => {
  const base = commit('a.txt', 'start\n');
  const head = commit('google-client.json', '{}\n');
  assert.deepEqual(scanTracked(dir).map((f) => f.rule), ['secret-file']);
  assert.deepEqual(checkRange(dir, `${base}..${head}`).map((f) => f.rule), ['secret-file']);
}));

test('accepts only full commit ids and fails on unknown ones', () => withRepo((dir) => {
  assert.throws(() => checkRange(dir, '--output=x'));
  assert.throws(() => checkRange(dir, `${'1'.repeat(40)}..${'2'.repeat(40)}`));
}));
