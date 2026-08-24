import {
  describe,
  expect,
  it,
} from "vitest"

import {
  canTransitionAssessmentWorkspace,
} from "./assessmentWorkspaceTransitionModel"


describe(
  "assessmentWorkspaceTransitionModel",
  () => {

    it(
      "allows preparation submission to QA",
      () => {

        expect(
          canTransitionAssessmentWorkspace(
            {
              from: "Preparation",
              to: "QASubmission",
              action: "submit",
            },
          ),
        )
          .toBe(true)

      },
    )


    it(
      "blocks invalid execution transition",
      () => {

        expect(
          canTransitionAssessmentWorkspace(
            {
              from: "Preparation",
              to: "Execution",
              action: "edit",
            },
          ),
        )
          .toBe(false)

      },
    )


    it(
      "allows execution closure",
      () => {

        expect(
          canTransitionAssessmentWorkspace(
            {
              from: "Execution",
              to: "Closure",
              action: "close",
            },
          ),
        )
          .toBe(true)

      },
    )

  },
)
