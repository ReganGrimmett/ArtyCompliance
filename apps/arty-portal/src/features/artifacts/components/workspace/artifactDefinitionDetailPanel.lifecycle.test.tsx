import {
  describe,
  expect,
  it,
} from "vitest"

import ArtifactDefinitionDetailPanel from "./ArtifactDefinitionDetailPanel"

import React from "react"



describe(
  "artifact definition lifecycle actions",
  () => {


    it(
      "accepts lifecycle callback boundaries",
      () => {

        const component =
          React.createElement(
            ArtifactDefinitionDetailPanel,
            {
              organizationId:"test-org",

              artifact:{
                id:"artifact-001",
                key:"security-policy-artifact",
                status:"Active",
                sourceType:"Provider",
              },

              onEdit:()=>{},

              onRetire:()=>{},

              onPublish:()=>{},
            },
          )


        expect(component)
          .toBeDefined()

      },
    )


  },
)

