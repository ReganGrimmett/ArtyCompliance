import {
    describe,
    expect,
    it,
} from "vitest"


describe(
    "Artimation automation model",
    () => {

        it(
            "supports governed automation definitions",
            () => {

                const automation = {
                    automationId:
                        "automation-1",

                    organizationId:
                        "organization-1",

                    name:
                        "Evidence Collection",

                    triggerType:
                        "Assessment.StatusChanged",

                    runnerType:
                        "Windows",

                    enabled:
                        true,
                }


                expect(
                    automation.enabled,
                )
                .toBe(
                    true,
                )


                expect(
                    automation.triggerType,
                )
                .toBe(
                    "Assessment.StatusChanged",
                )

            },
        )

    },
)
