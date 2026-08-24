import {
  describe,
  expect,
  it,
} from "vitest"

import {
  checkAssessmentWorkflowGuard,
} from "./assessmentWorkflowGuardModel"


describe(
  "assessment productivity controls",
  () => {

    it(
      "allows authorized workflow action",
      () => {

        const result =
          checkAssessmentWorkflowGuard(
            true,
          )

        expect(
          result.allowed,
        )
          .toBe(
            true,
          )

      },
    )

  },
)
