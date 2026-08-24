import {
  describe,
  expect,
  it,
} from "vitest"

import {
  getAssessmentWorkspaceIntegratedActions,
  isAssessmentWorkspaceIntegratedActionAvailable,
} from "./assessmentWorkspaceActionIntegrationModel"


describe(
  "assessmentWorkspaceActionIntegrationModel",
  () => {

    it(
      "returns lifecycle available actions",
      () => {

        expect(
          getAssessmentWorkspaceIntegratedActions(
            {
              status: "Preparation",
              section: "documents",
              canViewWorkspace: true,
              canEditWorkspace: true,
              canSubmitWorkspace: true,
            },
          ),
        )
          .toContain(
            "submit",
          )

      },
    )


    it(
      "blocks actions unavailable in lifecycle",
      () => {

        expect(
          isAssessmentWorkspaceIntegratedActionAvailable(
            {
              status: "Execution",
              section: "documents",
              action: "submit",
              canViewWorkspace: true,
              canEditWorkspace: true,
            },
          ),
        )
          .toBe(false)

      },
    )


    it(
      "requires permission for lifecycle action",
      () => {

        expect(
          isAssessmentWorkspaceIntegratedActionAvailable(
            {
              status: "Closure",
              section: "closure",
              action: "close",
              canViewWorkspace: true,
              canCloseWorkspace: false,
            },
          ),
        )
          .toBe(false)

      },
    )

  },
)
