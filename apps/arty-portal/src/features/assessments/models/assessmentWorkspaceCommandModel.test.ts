import {
  describe,
  expect,
  it,
} from "vitest"

import {
  resolveAssessmentWorkspaceCommand,
} from "./assessmentWorkspaceCommandModel"


describe(
  "assessmentWorkspaceCommandModel",
  () => {

    it(
      "blocks commands without workspace access",
      () => {

        expect(
          resolveAssessmentWorkspaceCommand(
            {
              assessmentId: "assessment-1",
              section: "requirements",
              lifecycleState: "Preparation",
              action: "edit",
              canView: false,
              canEdit: true,
            },
          )
            .executable,
        )
          .toBe(false)

      },
    )


    it(
      "allows authorized workspace commands",
      () => {

        expect(
          resolveAssessmentWorkspaceCommand(
            {
              assessmentId: "assessment-1",
              section: "requirements",
              lifecycleState: "Preparation",
              action: "edit",
              canView: true,
              canEdit: true,
            },
          )
            .executable,
        )
          .toBe(true)

      },
    )

  },
)
