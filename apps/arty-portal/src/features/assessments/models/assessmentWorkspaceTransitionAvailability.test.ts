import {
  describe,
  expect,
  it,
} from "vitest"

import {
  isAssessmentWorkspaceTransitionAvailable,
} from "./assessmentWorkspaceTransitionAvailability"


describe(
  "assessmentWorkspaceTransitionAvailability",
  () => {

    it(
      "shows valid preparation submission",
      () => {

        expect(
          isAssessmentWorkspaceTransitionAvailable(
            {
              currentState: "Preparation",
              targetState: "QASubmission",
              action: "submit",
            },
          ),
        )
          .toBe(true)

      },
    )


    it(
      "hides invalid execution transition",
      () => {

        expect(
          isAssessmentWorkspaceTransitionAvailable(
            {
              currentState: "Execution",
              targetState: "Preparation",
              action: "edit",
            },
          ),
        )
          .toBe(false)

      },
    )


    it(
      "allows execution closure transition",
      () => {

        expect(
          isAssessmentWorkspaceTransitionAvailable(
            {
              currentState: "Execution",
              targetState: "Closure",
              action: "edit",
            },
          ),
        )
          .toBe(true)

      },
    )

  },
)
