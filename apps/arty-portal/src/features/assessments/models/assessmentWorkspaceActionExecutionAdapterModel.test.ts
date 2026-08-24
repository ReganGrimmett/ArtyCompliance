import {
  describe,
  expect,
  it,
} from "vitest"

import {
  executeAssessmentWorkspaceAction,
} from "./assessmentWorkspaceActionExecutionAdapterModel"


describe(
  "assessmentWorkspaceActionExecutionAdapterModel",
  () => {

    it(
      "authorizes command without performing mutation",
      () => {

        expect(
          executeAssessmentWorkspaceAction(
            {
              assessmentId: "assessment-1",
              section: "requirements",
              lifecycleState: "Preparation",
              action: "submit",
              canView: true,
              canEdit: true,
            },
          ),
        )
          .toEqual(
            {
              executable: true,
              executed: false,
              reason:
                "Command authorized but execution adapter is pending API binding",
            },
          )

      },
    )


    it(
      "blocks unauthorized command execution",
      () => {

        expect(
          executeAssessmentWorkspaceAction(
            {
              assessmentId: "assessment-1",
              section: "requirements",
              lifecycleState: "Preparation",
              action: "submit",
              canView: true,
              canEdit: false,
            },
          )
            .executed,
        )
          .toBe(false)

      },
    )

  },
)
