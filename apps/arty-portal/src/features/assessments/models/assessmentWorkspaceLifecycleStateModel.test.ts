import {
  describe,
  expect,
  it,
} from "vitest"

import {
  isAssessmentWorkspaceLifecycleStateKnown,
  resolveAssessmentWorkspaceLifecycleState,
} from "./assessmentWorkspaceLifecycleStateModel"


describe(
  "assessmentWorkspaceLifecycleStateModel",
  () => {

    it(
      "resolves preparation state",
      () => {

        expect(
          resolveAssessmentWorkspaceLifecycleState(
            {
              status: "preparation",
            },
          ),
        )
          .toBe("Preparation")

      },
    )


    it(
      "resolves execution state",
      () => {

        expect(
          resolveAssessmentWorkspaceLifecycleState(
            {
              status: "execution",
            },
          ),
        )
          .toBe("Execution")

      },
    )


    it(
      "identifies unknown states",
      () => {

        expect(
          isAssessmentWorkspaceLifecycleStateKnown(
            {
              status: "unknown",
            },
          ),
        )
          .toBe(false)

      },
    )

  },
)
