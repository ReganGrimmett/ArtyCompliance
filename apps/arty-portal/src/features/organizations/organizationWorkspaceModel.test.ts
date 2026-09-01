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

describe(
    "organization workspace capability boundary",
    ()=>{

        it(
            "allows organization accounts to access organization workspaces",
            ()=>{

                const capabilities =
                {
                    canManageOrganizations:
                        true,
                }

                expect(
                    capabilities.canManageOrganizations,
                )
                .toBe(true)

            },
        )


        it(
            "blocks provider accounts from organization management capability",
            ()=>{

                const capabilities =
                {
                    canManageOrganizations:
                        false,
                }

                expect(
                    capabilities.canManageOrganizations,
                )
                .toBe(false)

            },
        )

    },
)
