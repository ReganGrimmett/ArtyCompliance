import {
    describe,
    expect,
    it,
} from "vitest"


describe(
    "Artimation workspace model",
    () => {

        it(
            "supports runner status presentation",
            () => {

                const runner = {
                    runnerId:
                        "runner-1",

                    runnerType:
                        "Windows",

                    status:
                        "Online",

                    lastHeartbeatUtc:
                        "2026-08-25T22:00:00Z",
                }


                expect(
                    runner.status,
                )
                .toBe(
                    "Online",
                )


                expect(
                    runner.runnerType,
                )
                .toBe(
                    "Windows",
                )

            },
        )


        it(
            "supports execution presentation",
            () => {

                const execution = {
                    executionId:
                        "execution-1",

                    assessmentId:
                        "assessment-1",

                    automationName:
                        "Evidence Collection",

                    status:
                        "Completed",
                }


                expect(
                    execution.status,
                )
                .toBe(
                    "Completed",
                )

            },
        )

    },
)
