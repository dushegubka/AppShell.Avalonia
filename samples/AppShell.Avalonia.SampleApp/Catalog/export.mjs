import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createContext, runInContext } from 'node:vm';

const sample = fileURLToPath(new URL('../', import.meta.url));
const repository = resolve(sample, '../..');
const localSite = join(repository, 'docs/site');

function siteReader(root) {
    if (root) return path => readFileSync(join(root, path), 'utf8');

    const git = (...args) => execFileSync('git', args, { cwd: repository, encoding: 'utf8' });
    for (const branch of ['refs/remotes/origin/gh-pages', 'refs/heads/gh-pages']) {
        const revision = git('for-each-ref', '--format=%(objectname)', branch).trim();
        if (revision) return path => git('show', revision + ':' + path);
    }
    throw new Error('Provide a documentation site path or fetch gh-pages.');
}

// Load the same data and walkthroughs as index.html, without the browser UI.
const readSite = siteReader(process.argv[2] || (existsSync(localSite) && localSite));
const context = createContext();
runInContext('window = globalThis', context);
for (const filename of [
    'data/handbook.js', 'data/recipes.js', 'examples/core.js', 'data/advanced-recipes.js',
    'examples/walkthroughs.js', 'data/expert-1.js', 'data/expert-2.js', 'data/expert-3.js',
    'data/expert-4.js', 'data/expert-5.js', 'data/field-cases.js', 'data/placements.js', 'data/features.js'
]) {
    runInContext(readSite(filename), context, { filename });
}
const { recipes, featureGroups, snippetPlaces } =
    runInContext('({ recipes, featureGroups, snippetPlaces })', context);

function localized(value, language) {
    const parts = (value ?? '').split('|');
    return (parts[language] ?? parts[0]).replaceAll('`', '').replaceAll('~', '\n\n').replaceAll('**', '').trim();
}

function article(recipe, group, places, language) {
    const translate = value => localized(value, language);
    const description = translate(recipe.desc || recipe.scenario);
    const paragraphs = new Set([description]);
    const add = value => {
        const paragraph = translate(value);
        if (paragraph) paragraphs.add(paragraph);
    };
    add(recipe.scenario);
    add(recipe.behavior);
    add(recipe.purpose);
    add(recipe.steps);
    let index = 0;
    for (const [title, body, snippets] of recipe.sections) {
        add(title);
        add(body);
        for (const source of [snippets].flat().filter(Boolean)) add(places[index++]);
    }
    for (const [label, , note] of recipe.cases ?? []) {
        add(label);
        add(note);
    }
    for (const [label, note] of recipe.states ?? []) {
        add(label);
        add(note);
    }
    if (recipe.troubleshooting) {
        add('Если результат отличается|Troubleshooting');
        add(recipe.troubleshooting);
    }
    paragraphs.delete(description);
    return {
        title: translate(recipe.title),
        group: translate(group),
        description,
        explanation: [...paragraphs].join('\n\n')
    };
}

function exportRecipe(recipe) {
    const slug = recipe.id;
    const feature = 'handbook/' + slug;
    const findGroup = path => featureGroups.find(group => group[2].some(entry => entry[0] === path));
    const [, group, links] = findGroup(feature) ?? findGroup('docs/' + recipe.guide);
    const blocks = recipe.sections.flatMap(section => [section[2]].flat().filter(Boolean));
    const places = recipe.places ?? snippetPlaces[slug];
    if (!blocks.length || blocks.length !== places?.length) throw new Error('Missing code or placement for ' + slug);
    const ru = article(recipe, group, places, 0);
    const en = article(recipe, group, places, 1);

    const xaml = new Set();
    const code = new Set();
    blocks.forEach((source, i) => {
        const target = source.trimStart().startsWith('<') ? xaml : code;
        target.add(source.trim());
    });
    const terms = [slug, recipe.guide, recipe.title, group, recipe.exampleTitle, ...places,
        ...links.filter(([path]) => path === feature).flatMap(([, title, api]) => [title, api]),
        ru.description, en.description, ru.explanation, en.explanation, ...blocks];
    const keywords = terms.join(' ').match(/[\p{L}_][\p{L}\d_]*/gu);
    return {
        Id: slug.replace(/(^|-)([a-z])/g, (_, prefix, letter) => letter.toUpperCase()),
        Slug: slug,
        DesktopOnly: recipe.desktopOnly === true,
        Title: ru.title,
        EnglishTitle: en.title,
        Description: ru.description,
        EnglishDescription: en.description,
        Explanation: ru.explanation,
        EnglishExplanation: en.explanation,
        Keywords: [...new Set(keywords)].join(' '),
        Group: ru.group,
        EnglishGroup: en.group,
        Xaml: [...xaml].join('\n\n'),
        Code: [...code].join('\n\n')
    };
}

const scenarios = JSON.parse(readFileSync(join(sample, 'Catalog/scenarios.json'), 'utf8'));
const handbook = recipes.map(exportRecipe);
for (const [index, recipe] of recipes.entries()) {
    if (!recipe.expert) continue;
    const [ru, en] = recipe.hint.split('|');
    scenarios[handbook[index].Id] = { ru, en, level: 4 };
}
for (const item of handbook) {
    const scenario = scenarios[item.Id];
    if (!scenario?.ru?.trim() || !scenario.en?.trim() || ![1, 2, 3, 4].includes(scenario.level))
        throw new Error('Missing instructions or difficulty for ' + item.Id);
    if (scenario.xamlFile) {
        item.Xaml = readFileSync(join(sample, scenario.xamlFile), 'utf8').trim();
        item.Keywords += ' ' + item.Xaml;
    }
    item.RussianHint = scenario.ru;
    item.EnglishHint = scenario.en;
    item.Level = scenario.level;
    item.Keywords += ' ' + scenario.ru + ' ' + scenario.en;
}
if (handbook.length < 130 || new Set(handbook.map(item => item.Id)).size !== handbook.length)
    throw new Error('Incomplete handbook or duplicate recipe IDs.');

const output = join(sample, 'obj');
mkdirSync(output, { recursive: true });
writeFileSync(join(output, 'Handbook.json'), JSON.stringify(handbook), 'utf8');
console.log(`Exported ${handbook.length} handbook recipes.`);
