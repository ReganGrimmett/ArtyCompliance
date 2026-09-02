import {
  describe,
  expect,
  it,
} from "vitest"

import {
  createArtifactWorkspaceArtifact,
} from "./artifactWorkspaceCommands"


describe(
  "artifact workspace command boundaries",
  () => {

    it(
      "returns unavailable upload session state when no upload input exists",
      async () => {

        const result =
          await createArtifactWorkspaceArtifact()

        expect(
          result.uploadSessionRequired,
        )
        .toBe(true)

        expect(
          result.artifactDefinitionId,
        )
        .toBe("")

      },
    )


    it(
      "creates upload workflow boundary metadata",
      async () => {

        const file =
          new File(
            [
              "artifact-content",
            ],
            "evidence.pdf",
            {
              type:
                "application/pdf",
            },
          )


        const result =
          await createArtifactWorkspaceArtifact({
            organizationId:
              "org-1",

            artifactDefinitionId:
              "artifact-1",

            file,

            version:
              "1.0",

            notes:
              "Initial upload",
          })


        expect(
          result.uploadSessionRequired,
        )
        .toBe(true)


        expect(
          result.fileName,
        )
        .toBe(
          "evidence.pdf",
        )


        expect(
          result.version,
        )
        .toBe(
          "1.0",
        )

      },
    )

  },
)
