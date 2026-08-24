import { describe, expect, it } from "vitest"
import { AssessmentWorkspaceProvider } from "./AssessmentWorkspaceContext"

describe("AssessmentWorkspaceContext", () => {
 it("exports provider", () => {
  expect(AssessmentWorkspaceProvider).toBeDefined()
 })
})
