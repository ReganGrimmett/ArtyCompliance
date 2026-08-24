import {
  describe,
  expect,
  it,
} from "vitest"

import {
  projectAssessmentWorkspaceState,
} from "./assessmentWorkspaceStateProjectionModel"


describe(
  "assessmentWorkspaceStateProjectionModel",
  () => {

    it(
      "projects governed workspace state",
      () => {

        const projection =
          projectAssessmentWorkspaceState(
            {
              assessmentId: "assessment-1",
              lifecycleState: "Preparation",
              canViewWorkspace: true,
              canEditWorkspace: true,
              canSubmitWorkspace: true,
            },
          )


        expect(
          projection.assessmentId,
        )
          .toBe("assessment-1")


        expect(
          projection.lifecycle.state,
        )
          .toBe("Preparation")

      },
    )

  },
)
