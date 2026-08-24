import {
  describe,
  expect,
  it,
} from "vitest"

import {
  resolveAssessmentWorkspaceActionSurface,
} from "./assessmentWorkspaceActionSurfaceModel"


describe(
  "assessmentWorkspaceActionSurfaceModel",
  () => {

    it(
      "exposes editable preparation actions",
      () => {

        const surface =
          resolveAssessmentWorkspaceActionSurface(
            {
              status: "Preparation",
              section: "documents",
              canViewWorkspace: true,
              canEditWorkspace: true,
              canSubmitWorkspace: true,
            },
          )

        expect(
          surface.canEdit,
        )
          .toBe(true)

        expect(
          surface.canSubmit,
        )
          .toBe(true)

      },
    )


    it(
      "exposes closure action only when permitted",
      () => {

        const surface =
          resolveAssessmentWorkspaceActionSurface(
            {
              status: "Closure",
              section: "closure",
              canViewWorkspace: true,
              canCloseWorkspace: true,
            },
          )

        expect(
          surface.canClose,
        )
          .toBe(true)

      },
    )


    it(
      "does not expose unauthorized actions",
      () => {

        const surface =
          resolveAssessmentWorkspaceActionSurface(
            {
              status: "Closure",
              section: "closure",
              canViewWorkspace: true,
              canCloseWorkspace: false,
            },
          )

        expect(
          surface.canClose,
        )
          .toBe(false)

      },
    )

  },
)
