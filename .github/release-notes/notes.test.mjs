import test from 'node:test';
import assert from 'node:assert/strict';
import { apiChanges, previousTag, render } from './notes.mjs';

const repo = 'dushegubka/AppShell.Avalonia';
const type = 'public sealed class AppShell.Avalonia.Controls.NavigationLayout';
const label = '    public object? OverflowButtonContent { get; init; }';
const sample = {
    repo, tag: 'v1.2.0', previous: 'v1.1.0',
    before: type, after: type + '\n' + label,
    files: ['samples/AppShell.Avalonia.SampleApp/Views/Catalog/LibraryPage.cs'],
    notes: { OverflowButtonContent: 'Содержимое кнопки.|Button content.' },
    commits: [{ sha: 'a'.repeat(40), title: 'Добавил содержимое кнопки' }]
};

test('beta releases compare against the previous stable version', () => {
    const tags = ['v1.0.2', 'v1.0.3-beta.1', 'v1.0.3'];
    assert.equal(previousTag('v1.0.3-beta.2', tags, tags), 'v1.0.2');
    assert.throws(() => previousTag('v1.0.3-beta.01', tags, tags));
});

test('uses the highest earlier published stable version in this history', () => {
    const reachable = ['v1.0.1', 'v1.1.2', 'v1.1.10', 'v1.1.11-rc.1', 'v1.1.15', 'v1.2.0', 'v2.0.0'];
    const published = [...reachable.filter(t => t !== 'v1.1.15'), 'v1.1.20'];
    assert.equal(previousTag('v1.2.0', published, reachable), 'v1.1.10');
    assert.equal(previousTag('v1.0.0', published, reachable), undefined);
    assert.throws(() => previousTag('main', published, reachable));
});

test('scopes overloads and identical members to their declaring type, ignoring order and line endings', () => {
    const other = type.replace('NavigationLayout', 'Other');
    const before = [type, label, '    public void Open()', '    public void Open(int id)', other, label];
    const after = [other, label, type, '    public void Open(int id)', '    public void Open()'];
    const changes = apiChanges(before.join('\r\n'), after.join('\n'));
    assert.equal(changes.length, 1);
    assert.equal(changes[0].owner, 'Controls.NavigationLayout');
    assert.deepEqual(changes[0].removed, [label.trim()]);
});

test('type constraints are part of the declaration, not the type name', () => {
    const first = type + '<TViewModel> where TViewModel : class';
    const second = first.replace('NavigationLayout', 'Other');
    const changes = apiChanges(first + '\n' + second, first);
    assert.equal(changes[0].owner, 'Controls.Other<TViewModel>');
});

test('renders Russian first, English second, exact package version, API descriptions and comparison', () => {
    const body = render(sample);
    assert.match(body, /Содержимое кнопки\.[\s\S]+Button content\./);
    assert.match(body, /NavigationLayout\.OverflowButtonContent/);
    assert.match(body, /compare\/v1\.1\.0\.\.\.v1\.2\.0/);
    assert.match(body, /Dushegubka.AppShell.Avalonia --version 1\.2\.0/);
    assert.doesNotMatch(body, /backward compatible|обратная совместимость/i);
});

test('reports changed signatures on both sides and does not invent a breaking change', () => {
    const body = render({ ...sample, before: sample.after, after: sample.after.replace('object?', 'string?') });
    assert.match(body, /- public object\? OverflowButtonContent/);
    assert.match(body, /\+ public string\? OverflowButtonContent/);
    assert.match(body, /Проверьте/);
    assert.match(body, /Review/);
});

test('first release and missing baselines never claim an unchanged API', () => {
    for (const previous of [undefined, 'v1.1.0']) {
        const body = render({ ...sample, previous, before: null });
        assert.doesNotMatch(body, /undefined|не изменил|unchanged/i);
        if (!previous) assert.doesNotMatch(body, /compare\//);
    }
});

test('no PRs, no descriptions, no API changes and untrusted commit titles', () => {
    const body = render({ ...sample, after: type, notes: {}, commits: [
        { sha: 'b'.repeat(40), title: 'Fix `x` </details> @everyone [link](https://bad.invalid)' }
    ] });
    assert.match(body, /не изменил/);
    assert.match(body, /unchanged/);
    assert.match(body, /\/commit\/bbbbbbbb/);
    assert.doesNotMatch(body, /@everyone|\[link\]\(/);
    assert.equal(body.match(/<details>/g).length, body.match(/<\/details>/g).length);
});

test('bounds a large diff while keeping the full comparison accessible', () => {
    const body = render({ ...sample, after: type + Array.from({ length: 3000 }, (_, i) =>
        '\n    public string Name' + i + ' { get; init; }').join('') });
    assert.ok(body.length < 30000);
    assert.match(body, /compare\//);
});

test('links the updated scenario in both languages and keeps desktop-only examples out of WASM', () => {
    const body = render({ ...sample, examples: [
        { Slug: 'more-menu', Title: 'Своё меню', EnglishTitle: 'Custom menu' },
        { Slug: 'windows', Title: 'Окна', EnglishTitle: 'Windows', DesktopOnly: true }
    ] });
    assert.match(body, /Своё меню.*sample\/\?lang=ru&recipe=more-menu/);
    assert.match(body, /Custom menu.*sample\/\?lang=en&recipe=more-menu/);
    assert.doesNotMatch(body, /recipe=windows/);
});

test('only paired author descriptions are promoted to bilingual highlights', () => {
    const commits = [
        { sha: 'a'.repeat(40), title: 'One', ru: 'Раздел сохраняется.', en: 'The section is retained.' },
        { sha: 'b'.repeat(40), title: 'Two', ru: 'Текст без перевода.' }
    ];
    const body = render({ ...sample, commits });
    assert.match(body, /Раздел сохраняется[\s\S]+The section is retained/);
    assert.doesNotMatch(body, /Текст без перевода/);
});

test('previews use the latest reachable release without inventing a version or install command', () => {
    const revision = 'a'.repeat(40);
    assert.equal(previousTag(undefined, ['v1.0.0', 'v2.0.0'], ['v1.0.0']), 'v1.0.0');
    const body = render({ ...sample, tag: undefined, revision });
    assert.ok(body.includes('/compare/v1.1.0...' + revision));
    assert.doesNotMatch(body, /dotnet add|undefined/);
});

test('large catalogs link to the Playground instead of repeating every recipe', () => {
    const examples = Array.from({ length: 60 }, (_, i) =>
        ({ Slug: 'demo-' + i, Title: 'Демо ' + i, EnglishTitle: 'Demo ' + i }));
    const body = render({ ...sample, examples });
    assert.equal(body.match(/&recipe=/g).length, 6);
    assert.match(body, /sample\/\?lang=en\)/);
});
