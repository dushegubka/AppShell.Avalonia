import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { previousTag, render } from './notes.mjs';

const api = 'tests/AppShell.Avalonia.Generators.Tests/Api/PublicApi.txt';
const git = (...args) => execFileSync('git', args, { encoding: 'utf8', maxBuffer: 8 * 1024 * 1024 });
const tag = process.argv[2] || undefined;
const published = readFileSync(0, 'utf8').trim().split(/\s+/);
const repo = process.env.GITHUB_REPOSITORY || 'dushegubka/AppShell.Avalonia';
const revision = git('rev-parse', tag ? 'refs/tags/' + tag + '^{commit}' : 'HEAD').trim();
const previous = previousTag(tag, published, git('tag', '--merged', revision, '--list', 'v*').split(/\r?\n/));
if (process.env.GITHUB_ACTIONS && revision !== git('rev-parse', 'HEAD').trim()) {
    throw new Error('Release tag does not match the tested revision');
}

function read(ref, path) {
    return git('ls-tree', '--name-only', ref, '--', path).trim() ? git('show', ref + ':' + path) : null;
}

// The documentation branch is optional. Read its data as JSON, never execute site scripts.
function catalog(name, fallback) {
    try {
        const source = read('origin/gh-pages', 'data/' + name + '.js');
        if (source) return JSON.parse(source.slice(source.indexOf('=') + 1).trim().replace(/;$/, ''));
    } catch (error) {
        console.warn('Skipping documentation metadata:', name, error.message);
    }
    return fallback;
}

function themeNames(ref, files) {
    const names = new Set();
    for (const file of files) {
        const source = read(ref, file) ?? '';
        for (const [, name] of source.matchAll(/<ControlTheme\s[^>]*?x:Key="\{x:Type ([\w.:]+)\}"/g)) names.add(name);
    }
    return names;
}

// Reuse the same slug, platform availability and translations as the packaged sample.
function updatedExamples(files) {
    const sample = 'samples/AppShell.Avalonia.SampleApp/';
    const manifest = sample + 'Catalog/scenarios.json';
    const handbook = sample + 'obj/Handbook.json';
    if (!existsSync(handbook)) return [];
    const old = JSON.parse(read(previous, manifest) ?? '{}');
    const current = JSON.parse(read(revision, manifest) ?? '{}');
    return JSON.parse(readFileSync(handbook, 'utf8')).filter(({ Id }) => {
        const scenario = current[Id];
        return scenario && (JSON.stringify(old[Id]) !== JSON.stringify(scenario) ||
            (scenario.xamlFile && files.includes(sample + scenario.xamlFile)));
    });
}

function compare() {
    const range = previous + '..' + revision;
    const files = git('diff', '--no-renames', '--name-only', '-z', range).split('\0').filter(Boolean);
    const themeFiles = files.filter(path => path.startsWith('src/AppShell.Avalonia/Themes/') && path.endsWith('.axaml'));
    const oldThemes = themeNames(previous, themeFiles);
    const resources = catalog('resources', []);
    const themes = [...themeNames(revision, themeFiles)].filter(name => !oldThemes.has(name)).map(name =>
        [name, resources.find(row => row[2] === '{x:Type ' + name + '}')?.[4]]);

    // Optional paired Git trailers provide author-written descriptions of behavioral changes.
    const trailer = lang => '%(trailers:key=Release-Note-' + lang + ',valueonly,unfold,separator=%x20)';
    const format = ['%H', '%s', trailer('Ru'), trailer('En')].join('%x00');
    const commits = git('log', '--no-merges', '--format=' + format, range).split(/\r?\n/).filter(Boolean)
        .map(row => {
            const [sha, title, ru, en] = row.split('\0');
            return { sha, title, ru, en };
        });
    return {
        before: read(previous, api), after: read(revision, api), files, themes, commits, examples: updatedExamples(files),
        notes: catalog('notes', {}), topics: catalog('topics', [])
    };
}

process.stdout.write(render({ repo, tag, revision, previous, ...(previous && compare()) }));
