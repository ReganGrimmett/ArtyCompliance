import {
    describe,
    expect,
    it,
} from "vitest"


import {
    canOpenOrganizationWorkspace,
} from "./organizationWorkspaceModel"



describe(
    "organization workspace access model",
    ()=>{


        it(
            "allows valid target organization",
            ()=>{

                expect(
                    canOpenOrganizationWorkspace(
                        {
                            actorOrganizationId:
                                "actor",

                            targetOrganizationId:
                                "target",

                            isProviderAccess:
                                true,
                        },
                    ),
                )
                .toBe(true)

            },
        )



        it(
            "rejects missing target organization",
            ()=>{

                expect(
                    canOpenOrganizationWorkspace(
                        {
                            actorOrganizationId:
                                "actor",

                            targetOrganizationId:
                                "",

                            isProviderAccess:
                                false,
                        },
                    ),
                )
                .toBe(false)

            },
        )

    },
)
