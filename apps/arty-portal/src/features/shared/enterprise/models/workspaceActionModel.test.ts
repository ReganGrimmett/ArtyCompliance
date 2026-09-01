import {
  describe,
  expect,
  it,
} from "vitest"

import {
  evaluateWorkspaceAction,
} from "./workspaceActionModel"



describe(
  "workspace action capability evaluation",
  ()=>{


    it(
      "allows actions with matching permissions",
      ()=>{

        const result =
          evaluateWorkspaceAction(
            {
              id:"view",
              label:"View",
              requiredPermission:"View",
            },
            {
              permissions:[
                "View",
              ],
              actorType:"Organization",
            },
          )

        expect(result.visible)
          .toBe(true)

        expect(result.enabled)
          .toBe(true)

      },
    )


    it(
      "blocks provider-only actions for organizations",
      ()=>{

        const result =
          evaluateWorkspaceAction(
            {
              id:"provider",
              label:"Provider",
              requiredPermission:"View",
              providerOnly:true,
            },
            {
              permissions:[
                "View",
              ],
              actorType:"Organization",
            },
          )

        expect(result.visible)
          .toBe(false)

      },
    )


    it(
      "blocks actions when required capability is missing",
      ()=>{

        const result =
          evaluateWorkspaceAction(
            {
              id:"organization",
              label:"Organization",
              requiredPermission:"View",
              requiredCapability:"canManageOrganizations",
            },
            {
              permissions:[
                "View",
              ],
              actorType:"Organization",
              capabilities:{
                canManageOrganizations:false,
              },
            },
          )

        expect(result.visible)
          .toBe(false)

      },
    )


    it(
      "allows actions when required capability exists",
      ()=>{

        const result =
          evaluateWorkspaceAction(
            {
              id:"organization",
              label:"Organization",
              requiredPermission:"View",
              requiredCapability:"canManageOrganizations",
            },
            {
              permissions:[
                "View",
              ],
              actorType:"Organization",
              capabilities:{
                canManageOrganizations:true,
              },
            },
          )

        expect(result.visible)
          .toBe(true)

      },
    )


  },
)





describe(
  "workspace toolbar capability regression",
  ()=>{

    it(
      "allows toolbar actions when capability and permission are present",
      ()=>{

        const result =
          evaluateWorkspaceAction(
            {
              id:"manage",
              label:"Actions",
              requiredPermission:"Manage",
              requiredCapability:"canManageOrganizations",
            },
            {
              permissions:[
                "Manage",
              ],
              actorType:"Provider",
              capabilities:{
                canManageOrganizations:true,
              },
            },
          )

        expect(result.visible)
          .toBe(true)

        expect(result.enabled)
          .toBe(true)

      },
    )


    it(
      "hides toolbar actions when capability is denied",
      ()=>{

        const result =
          evaluateWorkspaceAction(
            {
              id:"manage",
              label:"Actions",
              requiredPermission:"Manage",
              requiredCapability:"canManageOrganizations",
            },
            {
              permissions:[
                "Manage",
              ],
              actorType:"Organization",
              capabilities:{
                canManageOrganizations:false,
              },
            },
          )

        expect(result.visible)
          .toBe(false)

      },
    )

  },
)
