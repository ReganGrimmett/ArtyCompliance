import {
  describe,
  expect,
  it,
} from "vitest"

import {
  getAssessmentWorkspaceLifecycleUX,
} from "./assessmentWorkspaceLifecycleUXModel"


describe(
  "assessmentWorkspaceLifecycleUXModel",
  () => {

    it(
      "returns execution lifecycle presentation",
      () => {

        expect(
          getAssessmentWorkspaceLifecycleUX(
            "Execution",
          ),
        )
          .toEqual(
            {
              state:
                "Execution",

              label:
                "Execution",

              description:
                "Assessment execution is active",
            },
          )

      },
    )


    it(
      "returns closure presentation",
      () => {

        expect(
          getAssessmentWorkspaceLifecycleUX(
            "Closure",
          )
            .label,
        )
          .toBe("Closure")

      },
    )

  },
)
