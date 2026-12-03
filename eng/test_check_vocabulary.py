"""Independent rejection controls for authored vocabulary admission."""

import copy
import unittest

from check_vocabulary import CATALOGS, LANGUAGES, verify


FORMS = {
    "en": ("case", "matter"),
    "lv": ("lieta", "gadījums"),
    "ar": ("ملف", "قضية"),
    "ko": ("청구 건", "사건"),
    "ja": ("案件", "ケース"),
    "zh-Hans": ("案件", "个案"),
    "zh-Hant": ("案件", "個案"),
    "es": ("expediente", "caso"),
    "de": ("Fall", "Angelegenheit"),
}


def fixture():
    concept = {
        "id": "case",
        "definition": "A recorded claim.",
        "technicalNames": ["Case"],
    }
    for language, (allowed, forbidden) in FORMS.items():
        concept[language] = {"forms": [allowed], "rejected": [forbidden]}
    catalogs = {
        family: {
            language: {"fixture.label": {"text": f"{allowed} {index}"}}
            for language, (allowed, _) in FORMS.items()
        }
        for index, family in enumerate(CATALOGS)
    }
    for family in catalogs.values():
        family["en"]["fixture.label"]["terms"] = ["case"]
    return {"concepts": [concept], "sharedForms": {}}, catalogs


class VocabularyControls(unittest.TestCase):
    def test_baseline(self):
        self.assertEqual(verify(*fixture()), [])

    def test_undeclared_english_term(self):
        source, catalogs = fixture()
        catalogs[CATALOGS[0]]["en"]["fixture.label"]["terms"] = []
        self.assertTrue(any("undeclared English term case" in error for error in verify(source, catalogs)))

    def test_wrong_synonym_in_every_language_and_catalog(self):
        for family in CATALOGS:
            for language in LANGUAGES:
                with self.subTest(family=family, language=language):
                    source, catalogs = fixture()
                    catalogs[family][language]["fixture.label"]["text"] = FORMS[language][1]
                    self.assertTrue(
                        any(f"{family}/{language}/fixture.label: rejected" in error for error in verify(source, catalogs))
                    )

    def test_english_alternate_sense_does_not_exempt_rejected_translation(self):
        source, catalogs = fixture()
        family = catalogs[CATALOGS[0]]
        family["en"]["fixture.label"] = {"text": "In case it is needed", "terms": [], "not": ["case"]}
        family["es"]["fixture.label"] = {"text": "Si hace falta"}
        self.assertEqual(verify(source, catalogs), [])

        family["es"]["fixture.label"]["text"] += " caso"
        self.assertEqual(
            verify(source, catalogs),
            [f"{CATALOGS[0]}/es/fixture.label: rejected form for case"],
        )

    def test_a_form_has_one_owner_unless_shared(self):
        source, catalogs = fixture()
        other = copy.deepcopy(source["concepts"][0])
        other["id"] = "other"
        source["concepts"].append(other)
        with self.assertRaisesRegex(ValueError, "shared forms differ"):
            verify(source, catalogs)

    def test_duplicate_key_requires_a_distinct_context(self):
        source, catalogs = fixture()
        english = catalogs[CATALOGS[0]]["en"]
        english["duplicate.label"] = copy.deepcopy(english["fixture.label"])
        for language in LANGUAGES[1:]:
            translations = catalogs[CATALOGS[0]][language]
            translations["duplicate.label"] = copy.deepcopy(translations["fixture.label"])
        self.assertTrue(any("Duplicate English message" in error for error in verify(source, catalogs)))
        english["duplicate.label"]["context"] = "Case-count column heading"
        self.assertEqual(verify(source, catalogs), [])

    def test_arabic_marks_and_case_are_ignored_for_word_identity(self):
        source, catalogs = fixture()
        catalogs[CATALOGS[0]]["ar"]["fixture.label"]["text"] = "مَلَفّ"
        catalogs[CATALOGS[0]]["de"]["fixture.label"]["text"] = "FALL"
        self.assertEqual(verify(source, catalogs), [])
