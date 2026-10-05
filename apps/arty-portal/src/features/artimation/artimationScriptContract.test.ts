import { expect, it } from 'vitest'
import { parseScriptContract } from './artimationScriptContract'
it('rejects extra authority or source fields in an advanced Script contract', () => {
  expect(() => parseScriptContract('{"parameters":[],"outputs":[],"requiredModules":[],"requiredRunnerCapabilities":[],"content":"hidden override"}')).toThrow()
  expect(() => parseScriptContract('{"parameters":[],"outputs":[],"requiredModules":[],"requiredRunnerCapabilities":[],"targetOrganizationId":"other"}')).toThrow()
})
it('requires all typed collection fields', () => {
  expect(() => parseScriptContract('{}')).toThrow()
  expect(() => parseScriptContract('null')).toThrow()
  expect(() => parseScriptContract('{"parameters":{},"outputs":[],"requiredModules":[],"requiredRunnerCapabilities":[]}')).toThrow()
})
it('accepts the complete bounded contract without altering source', () => {
  expect(parseScriptContract('{"parameters":[],"outputs":[],"requiredModules":[],"requiredRunnerCapabilities":[]}')).toEqual({ parameters: [], outputs: [], requiredModules: [], requiredRunnerCapabilities: [] })
})
