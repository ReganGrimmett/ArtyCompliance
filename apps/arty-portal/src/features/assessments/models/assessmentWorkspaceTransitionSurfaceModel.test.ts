import {
  describe,
  expect,
  it,
} from "vitest"

import {
  resolveAssessmentWorkspaceTransitionSurface,
} from "./assessmentWorkspaceTransitionSurfaceModel"


describe(
  "assessmentWorkspaceTransitionSurfaceModel",
  () => {

    it(
      "allows valid preparation submission transition",
      () => {

        expect(
          resolveAssessmentWorkspaceTransitionSurface(
            {
              from: "Preparation",
              to: "QASubmission",
              action: "submit",
            },
          )
            .available,
        )
          .toBe(true)

      },
    )


    it(
      "blocks invalid lifecycle transition",
      () => {

        expect(
          resolveAssessmentWorkspaceTransitionSurface(
            {
              from: "Execution",
              to: "QASubmission",
              action: "submit",
            },
          )
            .available,
        )
          .toBe(false)

      },
    )


    it(
      "requires close action for closure transition",
      () => {

        expect(
          resolveAssessmentWorkspaceTransitionSurface(
            {
              from: "Closure",
              to: "Completed",
              action: "close",
            },
          )
            .available,
        )
          .toBe(true)

      },
    )

  },
)
