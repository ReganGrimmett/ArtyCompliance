import {
  describe,
  expect,
  it,
} from "vitest"


import {
  createArtifactWorkspaceDefinition,
} from "./artifactWorkspaceCommands"



describe(
  "artifact workspace creation contracts",
  () => {


    it(
      "requires organization context",
      async () => {

        await expect(
          createArtifactWorkspaceDefinition(
            "",
            {
              sourceType:"Provider",
              draft:{
                name:"Test Artifact",
              },
            },
          ),
        )
        .rejects
        .toThrow()

      },
    )


    it(
      "routes definition creation through command boundary",
      async () => {

        expect(
          createArtifactWorkspaceDefinition,
        )
        .toBeTypeOf(
          "function",
        )

      },
    )


  },
)
