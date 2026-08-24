import {
  describe,
  expect,
  it,
} from "vitest"

import {
  isAssessmentWorkspaceTransitionVisible,
} from "./assessmentWorkspaceTransitionPresentationModel"


describe(
  "assessmentWorkspaceTransitionPresentationModel",
  () => {

    it(
      "shows valid preparation submission transition",
      () => {

        expect(
          isAssessmentWorkspaceTransitionVisible(
            {
              currentState:
                "Preparation",

              targetState:
                "QASubmission",

              action:
                "submit",
            },
          ),
        )
          .toBe(true)

      },
    )


    it(
      "hides invalid execution to QA transition",
      () => {

        expect(
          isAssessmentWorkspaceTransitionVisible(
            {
              currentState:
                "Execution",

              targetState:
                "QASubmission",

              action:
                "submit",
            },
          ),
        )
          .toBe(false)

      },
    )

  },
)
