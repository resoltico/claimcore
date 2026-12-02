"""Validate authored vocabulary before contract publication."""

import argparse
import collections
import json
from pathlib import Path
import re
import sys
import unicodedata

LANGUAGES = ("en", "lv", "ar", "ko", "ja", "zh-Hans", "zh-Hant", "es", "de")
CATALOGS = (
    "src/ClaimCore.Presentation/Messages/Localization",
    "src/ClaimCore.Cli/Localization",
    "web/locales",
)
PLACEHOLDER = re.compile(r"\{[A-Za-z][A-Za-z0-9_]*\}")


def normalize(text):
    return "".join(
        rune for rune in unicodedata.normalize("NFC", text).casefold()
        if rune != "ـ" and not (
            unicodedata.category(rune) == "Mn"
            and unicodedata.name(rune, "").startswith("ARABIC")
        )
    )


def form_pattern(form, language):
    escaped = re.escape(normalize(form))
    if language == "en":
        escaped = r"(?<!\w)" + escaped + r"(?!\w)"
    return re.compile(escaped)


def load_json(path):
    def unique(pairs):
        answer = dict(pairs)
        if len(pairs) != len(answer):
            raise ValueError(f"Duplicate JSON key in {path}")
        return answer

    return json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique)


def read_concepts(source):
    entries = source["concepts"]
    concepts = {entry["id"]: entry for entry in entries}
    if len(concepts) != len(entries):
        raise ValueError("A concept ID has multiple definitions.")
    registered = {}
    for language in LANGUAGES:
        owners = collections.defaultdict(set)
        for name, entry in concepts.items():
            if not entry["definition"].strip() or not entry["technicalNames"]:
                raise ValueError(f"Missing definition or technical names for {name}.")
            forms = entry[language]["forms"]
            if not forms or any(not normalize(form).strip() for form in forms + entry[language]["rejected"]):
                raise ValueError(f"Empty vocabulary form for {language}/{name}.")
            for form in forms:
                owners[normalize(form)].add(name)
        shared = {
            normalize(form): set(names)
            for form, names in source["sharedForms"].get(language, {}).items()
        }
        actual_shared = {form: names for form, names in owners.items() if len(names) > 1}
        if actual_shared != shared:
            raise ValueError(f"Declared shared forms differ from vocabulary ownership for {language}.")
        registered[language] = {
            name: (
                [form_pattern(form, language) for form in entry[language]["forms"]],
                [form_pattern(form, language) for form in entry[language]["rejected"]],
            )
            for name, entry in concepts.items()
        }
    return concepts, registered


def mask_forms(text, forms):
    matched = [match.span() for pattern in forms for match in pattern.finditer(text)]
    chars = list(text)
    for start, end in matched:
        chars[start:end] = ["\0"] * (end - start)
    return "".join(chars)


def english_terms(entry, valid, location):
    if not isinstance(entry, dict) or set(entry) - {"text", "terms", "not", "context"}:
        raise ValueError(f"English entry needs text and vocabulary declarations in {location}.")
    terms = entry["terms"]
    other = entry.get("not", [])
    if not isinstance(terms, list) or not isinstance(other, list):
        raise ValueError(f"Vocabulary declarations must be lists in {location}.")
    if len(set(terms)) != len(terms) or len(set(other)) != len(other) or set(terms) & set(other):
        raise ValueError(f"Duplicate or conflicting term declarations in {location}.")
    if set(terms + other) - valid:
        raise ValueError(f"Unknown concept in {location}.")
    if "context" in entry and not entry["context"].strip():
        raise ValueError(f"An English context cannot be blank in {location}.")
    return set(terms), set(other)


def role(key):
    suffix = key.rsplit(".", 1)[-1]
    return suffix if suffix in {"label", "shortLabel", "meaning", "hint", "rule", "done", "prompt"} else "message"


def verify(source, catalogs):
    concepts, registered = read_concepts(source)
    repeated = collections.defaultdict(list)
    errors = []
    for family, translations in catalogs.items():
        for key, entry in translations["en"].items():
            location = f"{family}/en/{key}"
            terms, other = english_terms(entry, set(concepts), location)
            text = normalize(PLACEHOLDER.sub("", entry["text"]))
            english = registered["en"]
            present = {
                name for name, (forms, _) in english.items()
                if any(pattern.search(text) for pattern in forms)
            }
            for name in sorted(present - terms - other):
                errors.append(f"{location}: undeclared English term {name}")
            for name in sorted((terms | other) - present):
                errors.append(f"{location}: absent English term {name}")
            for name, (_, rejected) in english.items():
                if any(pattern.search(text) for pattern in rejected):
                    errors.append(f"{location}: rejected English form for {name}")
            repeated[(entry["text"], tuple(sorted(terms)), role(key))].append(
                (location, entry.get("context"))
            )
            for language in LANGUAGES[1:]:
                translated = translations[language].get(key)
                if translated is None:
                    errors.append(f"{family}/{language}/{key}: missing translation")
                    continue
                if set(translated) & {"terms", "not", "context"}:
                    errors.append(f"{family}/{language}/{key}: translation redeclares vocabulary")
                location = f"{family}/{language}/{key}"
                text = normalize(PLACEHOLDER.sub("", translated["text"]))
                vocabulary = registered[language]
                for name in sorted(terms):
                    if not any(pattern.search(text) for pattern in vocabulary[name][0]):
                        errors.append(f"{location}: missing form of {name}")
                masked = mask_forms(text, (form for name in terms for form in vocabulary[name][0]))
                for name, (_, rejected) in vocabulary.items():
                    if name not in other and any(pattern.search(masked) for pattern in rejected):
                        errors.append(f"{location}: rejected form for {name}")
    for matches in repeated.values():
        contexts = [context for _, context in matches if context is not None]
        if len(matches) > 1 and (len(contexts) < len(matches) - 1 or len(contexts) != len(set(contexts))):
            errors.append("Duplicate English message requires distinct meaning or grammar: " + ", ".join(location for location, _ in matches))
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--concept", action="append", default=[])
    args = parser.parse_args()
    root = args.root
    try:
        source = load_json(root / "src/ClaimCore.Presentation/Messages/concepts.json")
        declared = {entry["id"] for entry in source["concepts"]}
        if args.concept and declared != set(args.concept):
            raise ValueError("Vocabulary definitions do not cover the closed Presentation concept set.")
        glossary = (root / "docs/glossary.md").read_text(encoding="utf-8")
        expected = [f'| {entry["en"]["forms"][0]} | {entry["definition"]} |' for entry in source["concepts"]]
        if [line for line in glossary.splitlines() if line.startswith("| ")][2:] != expected:
            raise ValueError("The glossary definitions differ from the Presentation concept set.")
        catalogs = {
            family: {language: load_json(root / family / f"{language}.json") for language in LANGUAGES}
            for family in CATALOGS
        }
        errors = verify(source, catalogs)
    except (OSError, ValueError, TypeError, KeyError) as error:
        print(error, file=sys.stderr)
        return 1
    for error in errors:
        print(error, file=sys.stderr)
    return 1 if errors else 0


if __name__ == "__main__":
    raise SystemExit(main())
