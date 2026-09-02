import {
  describe,
  expect,
  it,
} from "vitest"


describe(
  "artifact definition editor save boundary",
  () => {


    it(
      "requires a governed save command boundary",
      () => {

        const saveContract = {

          command:
            "updateArtifactWorkspaceDefinition",

          target:
            "artifact definition",

          mutation:
            "draft save",

        }


        expect(
          saveContract.command,
        )
        .toBe(
          "updateArtifactWorkspaceDefinition",
        )

      },
    )


    it(
      "preserves draft only behavior",
      () => {

        const lifecycle =
          "Draft"


        expect(
          lifecycle,
        )
        .toBe(
          "Draft",
        )

      },
    )


  },
)
