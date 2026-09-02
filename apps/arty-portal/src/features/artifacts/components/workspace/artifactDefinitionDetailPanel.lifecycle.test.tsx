import {
  describe,
  expect,
  it,
} from "vitest"


import ArtifactDefinitionDetailPanel from "./ArtifactDefinitionDetailPanel"



describe(
  "artifact definition lifecycle actions",
  () => {


    it(
      "accepts lifecycle callback boundaries",
      () => {

        const component =
          ArtifactDefinitionDetailPanel({

            artifact:{
              id:"artifact-001",
              name:"Security Policy Artifact",
              status:"Active",
              owner:"Provider",
            },

            onEdit:()=>{},

            onRetire:()=>{},

            onDelete:()=>{},

          })


        expect(component)
          .toBeDefined()

      },
    )


  },
)
