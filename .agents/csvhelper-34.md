# CsvHelper 34 migration

- Objective and status: ported the optional CSV codec to the CsvHelper 34.1.0 dependency already declared by the project.
- Decisions: use separate immutable reader and writer options, retain strict malformed and missing-field handling, and dispatch CsvHelper's generic record APIs using the collection's record type. CsvHelper 34 typed models need a generated or manual mapping. The delimiter is a single ASCII character, and headerless models specify column indexes.
- Affected files: the CSV codec and options, the package and repository READMEs, and the existing CSV round-trip test, model and test project reference.
- Checks: inspected the local CsvHelper 34.1.0 API documentation and official migration guide, parsed the project XML and changed C# syntax, verified the package README's argument alignment, and checked for legacy API references and whitespace errors.
- Open issues and next step: restore, build and test execution were deferred at the user's request. Run the CSV round-trip test after verification is authorized.
