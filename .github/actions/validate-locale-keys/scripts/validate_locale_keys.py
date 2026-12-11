import json
import sys
from pathlib import Path


def reject_duplicate_keys(pairs):
    result = {}

    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate key: {key}")
        result[key] = value

    return result


def load_json(path):
    with path.open("r", encoding="utf-8") as locale_file:
        return json.load(locale_file, object_pairs_hook=reject_duplicate_keys)


def flatten_keys(value, prefix=""):
    if not isinstance(value, dict):
        return set()

    keys = set()

    for key, child in value.items():
        full_key = f"{prefix}.{key}" if prefix else key

        if isinstance(child, dict):
            keys.update(flatten_keys(child, full_key))
        else:
            keys.add(full_key)

    return keys


if len(sys.argv) != 3:
    print(
        f"Usage: {Path(sys.argv[0]).name} "
        "<locales-path> <authoritative-source>"
    )
    sys.exit(2)

repository_root = Path.cwd().resolve()


def resolve_path(path):
    resolved_path = Path(path)
    if not resolved_path.is_absolute():
        resolved_path = repository_root / resolved_path
    return resolved_path.resolve()


locales_directory = resolve_path(sys.argv[1])
authoritative_source = sys.argv[2]

if not locales_directory.is_dir():
    print(f"::error::{locales_directory}: locale directory does not exist")
    sys.exit(1)

if (
    Path(authoritative_source).name != authoritative_source
    or "/" in authoritative_source
    or "\\" in authoritative_source
):
    print("::error::authoritative_source must be a file name, not a path")
    sys.exit(1)

if not locales_directory.is_relative_to(repository_root):
    print(f"::error::{locales_directory}: locale directory must be inside the workspace")
    sys.exit(1)

authoritative_path = (locales_directory / authoritative_source).resolve()
if not authoritative_path.is_relative_to(locales_directory):
    print("::error::authoritative source must resolve inside the locale directory")
    sys.exit(1)

if not authoritative_path.is_file():
    print(f"::error::{authoritative_path}: authoritative file does not exist")
    sys.exit(1)

try:
    authoritative_keys = flatten_keys(load_json(authoritative_path))
except (OSError, json.JSONDecodeError, ValueError) as error:
    print(f"::error::{authoritative_path}: {error}")
    sys.exit(1)

has_errors = False

for locale_path in sorted(locales_directory.glob("*.json")):
    resolved_locale_path = locale_path.resolve()
    if not resolved_locale_path.is_relative_to(locales_directory):
        print(f"::error::{locale_path}: locale file resolves outside the locale directory")
        has_errors = True
        continue

    if resolved_locale_path == authoritative_path:
        continue

    try:
        locale_keys = flatten_keys(load_json(resolved_locale_path))
    except (OSError, json.JSONDecodeError, ValueError) as error:
        print(f"::error::{locale_path}: {error}")
        has_errors = True
        continue

    missing_keys = sorted(authoritative_keys - locale_keys)
    extra_keys = sorted(locale_keys - authoritative_keys)

    if missing_keys or extra_keys:
        has_errors = True

        if missing_keys:
            print(f"::error::{locale_path}: missing keys:")
            for key in missing_keys:
                print(f"  - {key}")

        if extra_keys:
            print(f"::error::{locale_path}: extra keys:")
            for key in extra_keys:
                print(f"  - {key}")

if has_errors:
    sys.exit(1)

print("All locale key sets match en_US.json.")
