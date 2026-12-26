import { readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const [, , site, tag] = process.argv;
if (!/^v\d+\.\d+\.\d+$/.test(tag)) throw new Error(`Invalid release tag: ${tag}`);
const version = tag.slice(1);

// Limit substitutions to AppShell references. Historical test results and other packages stay pinned.
const reference = /(Dushegubka\.AppShell\.Avalonia(?: --version | |\.|\\?" Version=\\?")|<span>v(?=\d+\.\d+\.\d+<\/span> Avalonia )|AppShell\.Avalonia · )\d+\.\d+\.\d+/g;
const index = join(site, 'index.html');
let html = readFileSync(index, 'utf8');
for (const name of ['app.js', 'data/guides.js', 'course/project.js', 'course/viewer.js']) {
    const file = join(site, name);
    const source = readFileSync(file, 'utf8');
    if (!source.match(reference) || !html.includes(`src="${name}"`)) {
        throw new Error(`Missing AppShell version or script reference in ${name}`);
    }
    writeFileSync(file, source.replace(reference, (_, prefix) => prefix + version));
    html = html.replace(`src="${name}"`, `src="${name}?v=${version}"`);
}
writeFileSync(index, html);
console.log(`Documentation package version: ${version}`);
