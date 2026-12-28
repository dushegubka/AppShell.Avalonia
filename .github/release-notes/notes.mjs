const stable = /^v(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)$/;
const byVersion = new Intl.Collator('en', { numeric: true });

export function previousTag(tag, published, reachable) {
    const target = tag?.replace(/-beta\.[1-9]\d*$/, '');
    if (target !== undefined && !stable.test(target)) throw new Error('Expected vX.Y.Z or vX.Y.Z-beta.N');
    const history = new Set(reachable);
    return published.filter(t => stable.test(t) && history.has(t) && (!target || byVersion.compare(t, target) < 0))
        .sort(byVersion.compare).at(-1);
}

// The Roslyn snapshot lists types at column zero and their declarations indented.
// Retain full signatures, including overloads, parameter names and nullability.
function snapshot(text) {
    const types = new Map();
    let members;
    for (const line of text.split(/\r?\n/)) {
        if (!line.trim()) continue;
        if (!line.startsWith(' ')) {
            const owner = line.split(/ where | : |\(/, 1)[0].replaceAll(', ', ',').split(' ').at(-1);
            const name = owner.replace(/^AppShell\.Avalonia\./, '');
            if (types.has(name)) throw new Error('Duplicate API type: ' + name);
            members = new Set();
            types.set(name, members);
        }
        members.add(line.trim());
    }
    return types;
}

export function apiChanges(before, after) {
    const old = snapshot(before);
    const current = snapshot(after);
    const changes = [];
    for (const owner of new Set([...old.keys(), ...current.keys()])) {
        const a = old.get(owner) ?? new Set();
        const b = current.get(owner) ?? new Set();
        const added = [...b].filter(line => !a.has(line));
        const removed = [...a].filter(line => !b.has(line));
        if (added.length || removed.length) {
            changes.push({ owner, added, removed, newType: !old.has(owner) });
        }
    }
    return changes;
}

const areas = [
    ['src/AppShell.Avalonia/Navigation/', 'Навигация', 'Navigation'],
    ['src/AppShell.Avalonia/Controls/', 'Меню и панели', 'Menus and panels'],
    ['src/AppShell.Avalonia/Overlays/', 'Формы и уведомления', 'Forms and notifications'],
    ['src/AppShell.Avalonia/Lifecycle/', 'Жизненный цикл', 'Lifecycle'],
    ['src/AppShell.Avalonia/Themes/', 'Стили', 'Styles'],
    ['src/AppShell.Avalonia.Generators/', 'Генератор', 'Source generator'],
    ['samples/AppShell.Avalonia.SampleApp/', 'SampleApp', 'SampleApp'],
    ['README', 'Документация', 'Documentation'],
    ['.github/', 'Сборка и публикация', 'Build and publishing']
];

// Commit messages and descriptions are data, never raw GitHub Markdown.
function plain(value) {
    return value.replace(/[\r\n]+/g, ' ').replaceAll('@', '＠')
        .replace(/[\\`*_{}\[\]<>|~#]/g, '\\$&');
}

function description(pair, lang) {
    const [ru, en] = (pair ?? '').split('|');
    return ru && en ? ' — ' + plain(lang === 'ru' ? ru : en) : '';
}

function apiList(changes, data, lang) {
    const lines = [];
    for (const { owner, added, newType } of changes) {
        if (!added.length) continue;
        const simple = owner.split('.').at(-1);
        const topic = data.topics?.find(t => t.name === owner);
        const link = name => topic
            ? '[`' + name + '`](https://dushegubka.github.io/AppShell.Avalonia/#/' + lang + '/api/' + topic.id + ')'
            : '`' + name + '`';
        if (newType) {
            lines.push(link(simple) + description(topic?.desc, lang));
            continue;
        }
        const propertyName = line => line.match(/\b(\w+) \{ get;/)?.[1];
        for (const line of [...added].sort((a, b) => (propertyName(a) ?? a).localeCompare(propertyName(b) ?? b, 'en'))) {
            const property = propertyName(line);
            if (property) {
                lines.push(link(simple + '.' + property) + description(data.notes?.[property], lang));
            } else {
                lines.push(link(simple) + ' · `' + line.replaceAll('`', '′') + '`');
            }
        }
    }
    return lines;
}

function section(lines, title, bullets, lang) {
    if (!bullets.length) return;
    lines.push('### ' + title, '');
    const shown = bullets.slice(0, 10);
    for (const bullet of shown) lines.push('- ' + bullet.slice(0, 420));
    if (bullets.length > shown.length) {
        const rest = bullets.length - shown.length;
        lines.push(lang === 'ru' ? '- Ещё ' + rest + ' в полном сравнении.' : '- ' + rest + ' more in the full comparison.');
    }
    lines.push('');
}

export function render(data) {
    const { repo, tag, previous, before, after, files = [], commits = [], themes = [], examples = [] } = data;
    const url = 'https://github.com/' + repo;
    const changes = before && after ? apiChanges(before, after) : null;
    const lines = tag ? [
        '[NuGet](https://www.nuget.org/packages/Dushegubka.AppShell.Avalonia/' + tag.slice(1) + ') · ' +
        '[Документация](https://dushegubka.github.io/AppShell.Avalonia/#/ru/) · ' +
        '[Documentation](https://dushegubka.github.io/AppShell.Avalonia/#/en/)',
        '', '```sh', 'dotnet add package Dushegubka.AppShell.Avalonia --version ' + tag.slice(1), '```', ''
    ] : ['## К следующему релизу · Unreleased', ''];
    for (const lang of ['ru', 'en']) {
        const ru = lang === 'ru';
        lines.push(ru ? '## Русский' : '## English', '');
        if (!previous) {
            lines.push(ru ? 'Нет предыдущего стабильного релиза для сравнения.' : 'No previous stable release to compare.', '');
            continue;
        }
        const highlights = commits.filter(c => c.ru && c.en)
            .map(c => plain(c[lang]) + ' [↗](' + url + '/commit/' + c.sha + ')');
        section(lines, ru ? 'Изменения' : 'Changes', highlights, lang);
        if (!changes) {
            lines.push(ru ? 'Для сравнения API нет двух снимков.' : 'An API snapshot is missing for this comparison.', '');
        } else if (!changes.length) {
            lines.push(ru ? 'Публичные сигнатуры не изменились.' : 'Public API signatures are unchanged.', '');
        } else {
            if (changes.some(change => change.removed.length)) {
                lines.push(ru ? '> **Проверьте перед обновлением.** Изменены или удалены публичные сигнатуры. Подробности ниже.'
                    : '> **Review before upgrading.** Public signatures changed or were removed. See the diff below.', '');
            }
            section(lines, ru ? 'Публичный API' : 'Public API',
                apiList(changes, data, lang), lang);
        }
        section(lines, ru ? 'Новые темы контролов' : 'New control themes',
            themes.map(([name, desc]) => '`' + name + '`' + description(desc, lang)), lang);
        const playground = 'https://dushegubka.github.io/AppShell.Avalonia/sample/?lang=' + lang;
        const demos = examples.filter(item => !item.DesktopOnly);
        const links = demos.slice(0, 3).map(item => '[' + plain(ru ? item.Title : item.EnglishTitle) +
            '](' + playground + '&recipe=' + encodeURIComponent(item.Slug) + ')');
        if (demos.length > 3) links.push('[' + (ru ? 'Открыть каталог' : 'Browse all examples') + '](' + playground + ')');
        section(lines, ru ? 'Примеры в Playground' : 'Playground examples', links, lang);
        const touched = areas.filter(([prefix]) => files.some(path => path.startsWith(prefix)))
            .map(area => area[ru ? 1 : 2]);
        if (touched.length) lines.push((ru ? '**Изменения в коде**' : '**Changed areas**') +
            '  \n' + touched.join(' · '), '');
    }
    if (changes?.length) {
        const diff = changes.flatMap(c => [c.owner, ...c.removed.map(x => '- ' + x), ...c.added.map(x => '+ ' + x)])
            .join('\n').replaceAll('```', '′′′');
        lines.push('<details>', '<summary>Сигнатуры API · API diff</summary>', '', '```diff',
            diff.slice(0, 7000), ...(diff.length > 7000 ? ['…'] : []),
            '```', '', '</details>', '');
    }
    if (commits.length) {
        lines.push('<details>', '<summary>Исходные коммиты · Original commits (' + commits.length + ')</summary>', '');
        for (const { sha, title } of commits.slice(0, 30)) {
            lines.push('- [`' + sha.slice(0, 7) + '`](' + url + '/commit/' + sha + ') ' + plain(title.slice(0, 150)));
        }
        if (commits.length > 30) lines.push('- …');
        lines.push('', '</details>', '');
    }
    if (previous) lines.push('[Полное сравнение · Full changelog](' + url + '/compare/' + previous + '...' + (tag ?? data.revision) + ')');
    return lines.join('\n').trimEnd() + '\n';
}
