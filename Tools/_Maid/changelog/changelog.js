// Appends the changelog of a merged pull request to the Maid changelog.
// Based on https://github.com/DeltaV-Station/Delta-v/ (DebugOk), via the old Maid-14.
//
// Env: GITHUB_REPOSITORY, PR_NUMBER, CHANGELOG_FILE (path from the working directory), GITHUB_TOKEN (optional).
// Used by both the public repo and MaidPrivate (which fetches this script from the public repo).
//
// Entry ids are the merge time in Unix seconds: the public and private changelogs are merged into one tab
// by the client, and its unread tracking compares ids, so both repos need one increasing sequence.
//
// PR body format (HTML comments are ignored):
//   :cl: OptionalAuthor
//   - add: Something new.
//   - remove: / tweak: / fix: ...

const fs = require("fs");
const path = require("path");
const yaml = require("js-yaml");

const HeaderRegex = /^\s*(?::cl:|🆑) *([a-z0-9_\- ,]+)?\s+/im; // :cl: or 🆑, then optional author
const EntryRegex = /^ *[*-]? *(add|remove|tweak|fix): *([^\n\r]+)\r?$/gim; // optional bullet, type, message
const CommentRegex = /<!--.*?-->/gs;

const Types = { add: "Add", remove: "Remove", tweak: "Tweak", fix: "Fix" };
const Header = "Name: Maidlog\nOrder: -1\nEntries:\n";

const changelogPath = path.resolve(requireEnv("CHANGELOG_FILE"));

async function main() {
    const pr = await getPullRequest(requireEnv("GITHUB_REPOSITORY"), requireEnv("PR_NUMBER"));

    if (!pr.merged_at) {
        console.log("Pull request was not merged, skipping");
        return;
    }

    const body = (pr.body ?? "").replace(CommentRegex, "");

    const header = HeaderRegex.exec(body);
    if (!header) {
        console.log("No changelog found, skipping");
        return;
    }

    const changes = [...body.matchAll(EntryRegex)].map((m) => ({
        type: Types[m[1].toLowerCase()],
        message: m[2].trim(),
    }));

    if (changes.length === 0) {
        console.log("Changelog has no entries, skipping");
        return;
    }

    const entries = readEntries();
    const entry = {
        author: header[1]?.trim() || pr.user.login,
        changes,
        id: Math.floor(Date.parse(pr.merged_at) / 1000),
        // GitHub gives 2021-08-29T20:00:00Z; the game uses 2021-08-29T20:00:00.0000000+00:00.
        time: pr.merged_at.replace(/Z$/i, ".0000000+00:00"),
    };

    entries.push(entry);
    fs.writeFileSync(changelogPath, Header + yaml.dump(entries, { indent: 2, lineWidth: -1 }));

    console.log(`Added changelog entry ${entry.id} from PR #${process.env.PR_NUMBER}:`, entry);
}

async function getPullRequest(repository, number) {
    const headers = { Accept: "application/vnd.github+json" };
    if (process.env.GITHUB_TOKEN)
        headers.Authorization = `Bearer ${process.env.GITHUB_TOKEN}`;

    const resp = await fetch(`https://api.github.com/repos/${repository}/pulls/${number}`, { headers });
    if (!resp.ok)
        throw new Error(`GitHub API returned ${resp.status} for PR #${number}`);

    return resp.json();
}

function readEntries() {
    if (!fs.existsSync(changelogPath))
        return [];

    const data = yaml.load(fs.readFileSync(changelogPath, "utf8"));
    return Array.isArray(data?.Entries) ? data.Entries : [];
}

function requireEnv(name) {
    const value = process.env[name];
    if (!value)
        throw new Error(`${name} is not set`);
    return value;
}

main().catch((err) => {
    console.error(err);
    process.exit(1);
});
