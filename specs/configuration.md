# Configuration

How Bookmarker finds its configuration, what that configuration contains, and what happens on a
first run.

## Config location

Bookmarker reads a single root config file, `.bookmarker.json`. Its location resolves in this
order:

1. A `BookmarkerConfigPath` command-line argument or environment variable, when non-empty.
2. The `BookmarkerConfigPath` setting in `appsettings.local.json`, when non-empty.
3. The `BookmarkerConfigPath` setting in `appsettings.json`, when non-empty.
4. Otherwise `C:\Program Files\Bookmarker\.bookmarker.json`.

The default sits next to the executable rather than in `%USERPROFILE%` so the path is identical
whether the app runs interactively or as a Windows Service. A service runs under `SYSTEM` or
`LOCAL SERVICE`, whose home directory is not the developer's, so a profile-relative path would
resolve somewhere invisible.

## Local settings

`appsettings.local.json` sits beside `appsettings.json` in the install directory and holds
settings belonging to one machine. It is optional — absent, nothing changes — and it is loaded
behind every other settings file, so any setting it names beats `appsettings.json`. It is not
loaded last: environment variables and command-line arguments still override it, which keeps the
usual one-off `--Urls=…` working against a machine that has a local file.

It is neither shipped with the app nor committed to the repository. That is the whole point:
installing copies over the top of the existing folder, so `appsettings.json` is replaced on every
update while `appsettings.local.json` is left alone. A setting that must survive an upgrade
belongs there.

```json
{
  "BookmarkerConfigPath": "D:\\dotfiles\\.bookmarker.json"
}
```

Changes take effect on the next start; the file is read once at startup and is not watched.

Unlike the bookmark files, it is parsed strictly. The host loads it before the app exists, so a
syntax error stops the process rather than rendering an error page — the reading tolerance below
covers `.bookmarker.json` and content files only.

## Root config

The root config defines the tabs and, for each, the ordered list of content files that make it up:

```json
{
  "Tabs": [
    { "Name": "Work", "Files": ["C:\\proj\\.bookmarker.work.json"] },
    { "Name": "Personal", "Files": ["C:\\Users\\you\\.bookmarker.personal.json"] }
  ]
}
```

Each entry in `Files` is a path to a content file, either absolute or relative. A tab may list
several files; each renders as its own section within that tab.

### Relative paths

An entry that is not rooted is resolved against **the directory that contains the root config file
that is actually loaded** — the file `BookmarkerConfigPath` points to, or the default location
when it is not set. It is never resolved against the working directory or the install folder: a
Windows Service runs as `LocalSystem` with a working directory that means nothing to the user.

```json
{
  "Tabs": [
    { "Name": "Work", "Files": [".bookmarker.work.json", "../notes/.bookmarks.x.json"] }
  ]
}
```

With the root config at `D:\repo\bookmarks\.bookmarker.json`, those two entries resolve to
`D:\repo\bookmarks\.bookmarker.work.json` and `D:\repo\notes\.bookmarks.x.json`.

- **Absolute paths are used exactly as written.** A config that lists only absolute paths behaves
  as it always did.
- **Both separators work.** `sub/file.json` and `sub\file.json` name the same file, on every
  platform. `.` and `..` segments are honoured.
- **Resolved on every render.** The paths are worked out each time the root config is parsed, and
  nothing about them is remembered between renders, so they follow the config if
  `BookmarkerConfigPath` points somewhere else after a restart.
- **Why it exists.** When the root config and the content files live together in one synced
  repository, relative entries let one root config serve every machine, whatever folder the
  repository is cloned into, and keep working when that folder moves.

`BookmarkerConfigPath` itself should be an absolute path — the config location is the anchor
everything else is resolved from.

**Missing files are silently skipped.** Referencing a file that does not exist is not an error —
it lets a user list a file they intend to create, or keep a reference to a project drive that is
not currently mounted. This holds for relative entries too: a relative path that resolves to a
file that does not exist is skipped like any other, as is a blank entry.

### Where a file path is shown

Section titles come from each content file's own `name`, not from its path, so a path never
appears there. The one place a content file's path is shown is the parse-error section, titled
`[parse error] <filename>: <message>`, where `<filename>` is **the file name of the resolved path**
— the last segment, without its folder. That is the same text the configured entry ends with, so
relative entries read exactly as absolute ones always did: short enough for a heading, and enough
to know which file to open. The configured string is never shown, because a relative entry such as
`../notes/x.json` says nothing about where the file is until it has been resolved. The root config
error page and the page footer keep showing the full path of the root config file.

## Reading tolerance

Config and content files are hand-edited, so parsing is deliberately forgiving:

- Property names match case-insensitively.
- Trailing commas are accepted.

A file that cannot be parsed at all does not take the page down. A root config that fails to parse
renders an error page naming the file and the parser message. A content file that fails to parse
renders in place as a section titled `[parse error] <filename>: <message>` (see
[Where a file path is shown](#where-a-file-path-is-shown)), leaving every other section intact.

## First run

When the root config file does not exist, Bookmarker creates it along with a set of example
content files in the same directory:

| File | Purpose |
|---|---|
| `.bookmarker.json` | Root config referencing the companion files |
| `.bookmarker.welcome.json` | Example content |
| `.bookmarker.social.json` | Example content |
| `.bookmarker.google.json` | Example content |

Once the root config exists these files are never overwritten, and the first-run step does nothing
on subsequent starts. Users edit them freely.

## Port

The listening port comes from the standard ASP.NET Core `Urls` setting in `appsettings.json`.
Binding to all interfaces (`http://*:5069`) is required when running as a Windows Service.
