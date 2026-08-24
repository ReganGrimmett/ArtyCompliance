import {
  describe,
  expect,
  it,
} from "vitest"

import {
  resolveAssessmentWorkspaceActionCommand,
} from "./assessmentWorkspaceActionCommandIntegrationModel"


describe(
  "assessmentWorkspaceActionCommandIntegrationModel",
  () => {

    it(
      "resolves workspace command through shared command policy",
      () => {

        expect(
          resolveAssessmentWorkspaceActionCommand(
            {
              assessmentId: "assessment-1",
              section: "requirements",
              lifecycleState: "Preparation",
              action: "submit",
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
