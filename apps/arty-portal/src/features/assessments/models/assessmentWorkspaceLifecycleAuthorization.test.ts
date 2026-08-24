import {
  describe,
  expect,
  it,
} from "vitest"

import {
  canPerformAssessmentWorkspaceLifecycleAction,
} from "./assessmentWorkspaceLifecycleAuthorization"


describe(
  "assessmentWorkspaceLifecycleAuthorization",
  () => {

    it(
      "allows preparation editing",
      () => {

        expect(
          canPerformAssessmentWorkspaceLifecycleAction(
            {
              state: "Preparation",
              action: "edit",
            },
          ),
        )
          .toBe(true)

      },
    )


    it(
      "blocks closure before closure state",
      () => {

        expect(
          canPerformAssessmentWorkspaceLifecycleAction(
            {
              state: "Execution",
              action: "close",
            },
          ),
        )
          .toBe(false)

      },
    )


    it(
      "allows closing during closure",
      () => {

        expect(
          canPerformAssessmentWorkspaceLifecycleAction(
            {
              state: "Closure",
              action: "close",
            },
          ),
        )
          .toBe(true)

      },
    )

  },
)
