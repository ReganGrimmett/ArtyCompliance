import {
  describe,
  expect,
  it,
} from "vitest"

import {
  authorizeAssessmentWorkspaceAction,
  canPerformAssessmentWorkspaceAction,
  canPerformLifecycleControlledWorkspaceAction,
} from "./assessmentWorkspaceActionAuthorization"


describe(
  "assessmentWorkspaceActionAuthorization",
  () => {

    it(
      "allows viewing when workspace access exists",
      () => {

        expect(
          canPerformAssessmentWorkspaceAction(
            {
              section: "overview",
              action: "view",
              canViewWorkspace: true,
              canEditWorkspace: false,
              canSubmitWorkspace: false,
              canApproveWorkspace: false,
              canCloseWorkspace: false,
            },
          ),
        )
          .toBe(true)

      },
    )


    it(
      "blocks edit without edit permission",
      () => {

        expect(
          canPerformAssessmentWorkspaceAction(
            {
              section: "documents",
              action: "edit",
              canViewWorkspace: true,
              canEditWorkspace: false,
              canSubmitWorkspace: false,
              canApproveWorkspace: false,
              canCloseWorkspace: false,
            },
          ),
        )
          .toBe(false)

      },
    )


    it(
      "returns authorized action metadata",
      () => {

        expect(
          authorizeAssessmentWorkspaceAction(
            {
              section: "closure",
              action: "close",
              canViewWorkspace: true,
              canEditWorkspace: true,
              canSubmitWorkspace: true,
              canApproveWorkspace: true,
              canCloseWorkspace: true,
            },
          ),
        )
          .toEqual(
            {
              section: "closure",
              action: "close",
              authorized: true,
            },
          )

      },
    )

  },
)

import {
  canPerformWorkspaceTransitionAction,
} from "./assessmentWorkspaceActionAuthorization"


describe(
  "workspace transition authorization",
  () => {

    it(
      "allows valid QA workflow transition",
      () => {

        expect(
          canPerformWorkspaceTransitionAction(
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
      "blocks invalid lifecycle transition",
      () => {

        expect(
          canPerformWorkspaceTransitionAction(
            {
              from: "Preparation",
              to: "Closure",
              action: "close",
            },
          ),
        )
          .toBe(false)

      },
    )

  },
)

    it(
      "allows lifecycle action based on resolved status",
      () => {

        expect(
          canPerformLifecycleControlledWorkspaceAction(
            {
              status: "execution",
              action: "edit",
            },
          ),
        )
          .toBe(true)

      },
    )


    it(
      "blocks invalid lifecycle action based on resolved status",
      () => {

        expect(
          canPerformLifecycleControlledWorkspaceAction(
            {
              status: "execution",
              action: "close",
            },
          ),
        )
          .toBe(false)

      },
    )
