# yaml_schema_validator

`validate.py` is an unmodified copy of the script behind the `PaulRitter/yaml-schema-validator` GitHub Action
(https://github.com/PaulRitter/yaml-schema-validator, tag `v1`, commit `3d153666aa5d5cd6af5fd030c364aec8d8bfd7f4`),
MIT licensed, see `LICENSE`.

Upstream CI runs it through that Action. Maid's private CI (NewMaidPrivate-14) runs this copy inside an offline
container instead, because the Action runs with network access next to the checked-out files.

It is configured through environment variables, like the Action's inputs:

| Variable | Meaning |
|---|---|
| `INPUT_SCHEMA` | Yamale schema, e.g. `RobustToolbox/Schemas/rga.yml` |
| `INPUT_VALIDATORS_PATH` | Python file with custom Yamale validators, e.g. `RobustToolbox/Schemas/rga_validators.py` |
| `INPUT_PATH_PATTERN` | Regex matched (from the start) against every file path under the current directory, written as `/path/from/cwd` |
| `INPUT_STRICT` | `true` to fail on keys the schema doesn't know |

Needs `yamale`, `pyyaml` and whatever the validators import.
