# FolderPruner

FolderPruner is a small C# console utility that scans a starting directory and removes child folders that are:

- completely empty
- containing only unimportant files defined in a JSON exclusion list, and no child directories

The tool is designed to be **cautious**, **verbose**, and **testable**.  
It never deletes the root folder itself, only its child folders.

---

## Features

- Recursive folder analysis
- Deletes only child folders, never the root
- Supports two deletion cases:
  - empty folders
  - folders containing only excluded files and no child folders
- Deletes excluded files first, then deletes the folder only if it becomes empty
- JSON-based configuration
- Case-insensitive matching
- Supports:
  - exact file names
  - simple wildcard patterns
- Supports real cleanup cycles with `--cycles`
- Skips reparse points / junctions / symlinks
- Verbose console output
- Stops immediately on the first cleanup error
- Structured solution with separate projects for:
  - core logic
  - console app
  - automated tests

---

## Solution structure

```text
FolderPruner
├─ FolderPruner.Core
├─ FolderPruner.Console
└─ FolderPruner.Tests
```

### FolderPruner.Core

Contains the application logic:

- configuration loading
- exclusion matching
- folder analysis
- cleanup planning
- filesystem cleanup
- orchestration across cleanup cycles

### FolderPruner.Console

Contains the command-line application:

- argument parsing
- execution flow
- verbose output
- user confirmation

### FolderPruner.Tests

Contains automated tests for:

- matching logic
- configuration loading
- folder analysis
- cleanup behavior
- orchestration
- command-line parsing
- hardening scenarios

---

## How it works

### A folder is deletable if:

#### 1. It is empty

- no files
- no child directories

#### 2. It contains only excluded files

- no child directories
- all files match the exclusion rules in the JSON configuration

In that case, FolderPruner:

1. deletes the excluded files
2. verifies the folder is now empty
3. deletes the folder

---

## Important behavior

### The root folder is never deleted

The starting directory is analyzed, but it is never considered deletable.

### Cleanup is cycle-based

The `clean` command can run multiple cleanup cycles.

This matters in cases like:

```text
Root
└─ A
   └─ B
      └─ Thumbs.db
```

In the first cycle:

- `B` becomes deletable

After deleting `B`, folder `A` may become empty.

In a later cycle:

- `A` may then become deletable

This is why `clean --cycles N` can remove folders that were not directly deletable in the initial scan.

### `scan` only shows the current state

The `scan` command reports what is deletable **right now**, not what may become deletable in later cleanup cycles.

### Reparse points are skipped

Folders that are reparse points, junctions, or symbolic links are not traversed and not deleted.

---

## Configuration

FolderPruner uses a required JSON file named `folderpruner.json`.

If `--config` is not specified, the application looks for `folderpruner.json` in the executable directory.

### Example configuration

```json
{
  "ExactFileNames": [
    "Thumbs.db",
    "desktop.ini",
    ".DS_Store"
  ],
  "FilePatterns": [
    "*.tmp",
    "~$*"
  ]
}
```

### Matching rules

A file is considered excluded if its **file name** matches at least one rule:

- exact match from `ExactFileNames`
- wildcard match from `FilePatterns`

Matching is case-insensitive.

### Supported wildcards

- `*` = zero or more characters
- `?` = exactly one character

Examples:

- `*.tmp`
- `~$*`
- `thumbs*.db`

---

## Usage

### Scan current deletable folders

```bash
FolderPruner.Console scan "C:\MyRootFolder"
```

### Scan with custom config

```bash
FolderPruner.Console scan "C:\MyRootFolder" --config "C:\Config\folderpruner.json"
```

### Clean with up to 3 cycles

```bash
FolderPruner.Console clean "C:\MyRootFolder" --cycles 3
```

### Clean with custom config

```bash
FolderPruner.Console clean "C:\MyRootFolder" --config "C:\Config\folderpruner.json" --cycles 3
```

---

## Command line syntax

```text
FolderPruner.Console scan  "C:\RootFolder" [--config "C:\folderpruner.json"]
FolderPruner.Console clean "C:\RootFolder" [--config "C:\folderpruner.json"] [--cycles 3]
```

### Parameters

- `scan`
  - analyzes the current state only
- `clean`
  - executes real cleanup cycles
- `--config`
  - optional custom path for the JSON config file
- `--cycles`
  - optional maximum number of cleanup cycles
  - only meaningful with `clean`
  - must be greater than zero

---

## Example output

### Scan

```text
Comando : scan
Root    : C:\Test
Config  : C:\Tools\FolderPruner\folderpruner.json
------------------------------------------------------------------------
CICLO 1
- Cartelle figlie analizzate          : 12
- Cartelle candidabili alla pulizia   : 3
- Cartelle saltate (reparse point)    : 1
- Cartelle mantenute                  : 8

Cartelle candidate alla pulizia:
  [DELETE] C:\Test\Temp1
           Motivo: Cartella vuota.
  [DELETE] C:\Test\Temp2
           Motivo: La cartella contiene solo file esclusi e nessuna sottocartella.
           File esclusi da eliminare:
             - C:\Test\Temp2\Thumbs.db
             - C:\Test\Temp2\desktop.ini
------------------------------------------------------------------------
```

### Clean

```text
Comando : clean
Root    : C:\Test
Config  : C:\Tools\FolderPruner\folderpruner.json
Cycles  : 3
------------------------------------------------------------------------
ATTENZIONE:
Il comando clean può eseguire fino a 3 cicli reali di pulizia.
Dopo la rimozione delle cartelle del primo ciclo, alcune cartelle padre
potrebbero diventare vuote e risultare cancellabili nei cicli successivi.
------------------------------------------------------------------------

Procedo con la cancellazione? (S/N):
```

---

## Safety notes

FolderPruner was designed to reduce accidental deletions, but it is still a deletion tool.

Before running it on real data:

1. run `scan` first
2. test on a sandbox folder
3. make sure your exclusion rules are correct
4. verify the selected root path carefully
5. keep backups for important data

The tool:

- never deletes the root folder
- skips reparse points
- stops immediately on the first cleanup error

However, if an error happens during cleanup, some earlier folders may already have been deleted.

---

## Building

From the solution root:

```bash
dotnet build
```

---

## Running tests

```bash
dotnet test
```

Verbose test output:

```bash
dotnet test --logger "console;verbosity=detailed"
```

---

## Target framework

The project currently targets:

- .NET 9

It can easily be adapted to .NET 8 if preferred.

---

## Current test coverage

The project includes tests for:

- wildcard matching
- exact-name matching
- JSON config loading and validation
- folder analysis
- folder ordering
- cleanup execution
- multi-cycle cleanup orchestration
- command-line parsing
- hardening scenarios such as:
  - readonly excluded files
  - missing folders
  - invalid candidates
  - unexpected files appearing after analysis
  - locked excluded files
  - Unicode file names
  - deep directory trees

---

## Limitations

The current implementation intentionally keeps the design simple.

Not included yet:

- predictive multi-cycle scan simulation
- file logging
- non-interactive force mode
- environment-specific reparse point integration tests
- ACL/permission scenario tests in the standard suite
- GUI version

---

## Suggested workflow

Recommended usage:

1. create or review `folderpruner.json`
2. run `scan`
3. inspect the output carefully
4. run `clean --cycles N` on a test folder
5. only then use it on real folders

---

## License

Add the license you prefer for this repository here.

For example:

- MIT
- Apache-2.0
- proprietary internal use

---

## Future improvements

Possible next steps:

- remove `FluentAssertions` dependency from tests
- add file logging
- add `--yes` / non-interactive mode
- add GitHub Actions CI
- add packaged Release build for Windows
- add optional export of cleanup report
