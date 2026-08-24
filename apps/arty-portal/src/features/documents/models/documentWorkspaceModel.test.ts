import {
  describe,
  expect,
  test,
} from "vitest"

import {
  createDocumentWorkspaceState,
} from "./documentWorkspaceModel"


describe(
  "document workspace model",
  () => {

    test(
      "creates document workspace state",
      () => {

        expect(
          createDocumentWorkspaceState(
            {
              documentId:"1",
              name:"Policy",
              status:"Draft",
              version:"1.0",
            },
          ).name,
        )
        .toBe("Policy")

      },
    )

  },
)
