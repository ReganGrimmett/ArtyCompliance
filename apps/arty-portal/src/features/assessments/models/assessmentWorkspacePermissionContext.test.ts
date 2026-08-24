import {
  describe,
  expect,
  it,
} from "vitest"

import {
  canAccessAssessmentWorkspaceSection,
  createAssessmentWorkspacePermissionContext,
} from "./assessmentWorkspacePermissionContext"


describe(
  "assessmentWorkspacePermissionContext",
  () => {

    it(
      "defaults workspace access to denied",
      () => {

        expect(
          createAssessmentWorkspacePermissionContext()
            .canViewWorkspace,
        )
          .toBe(false)

      },
    )


    it(
      "allows configured sections",
      () => {

        const context =
          createAssessmentWorkspacePermissionContext(
            {
              canViewWorkspace: true,
              allowedSections: [
                "requirements",
              ],
            },
          )

        expect(
          canAccessAssessmentWorkspaceSection(
            context,
            "requirements",
          ),
        )
          .toBe(true)

      },
    )


    it(
      "blocks unavailable sections",
      () => {

        const context =
          createAssessmentWorkspacePermissionContext(
            {
              canViewWorkspace: true,
              allowedSections: [
                "documents",
              ],
            },
          )

        expect(
          canAccessAssessmentWorkspaceSection(
            context,
            "closure",
          ),
        )
          .toBe(false)

      },
    )

  },
)
