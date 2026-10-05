import type { ScriptDraft } from '../../services/api/artimationAuthoring'
export type ScriptContract = Pick<ScriptDraft, 'parameters' | 'outputs' | 'requiredModules' | 'requiredRunnerCapabilities'>
export function serializeScriptContract(draft: ScriptDraft) {
  return JSON.stringify({ parameters: draft.parameters, outputs: draft.outputs,
    requiredModules: draft.requiredModules, requiredRunnerCapabilities: draft.requiredRunnerCapabilities }, null, 2)
}
export function parseScriptContract(text: string): ScriptContract {
  const value: unknown = JSON.parse(text)
  const keys = ['parameters', 'outputs', 'requiredModules', 'requiredRunnerCapabilities']
  if (!value || typeof value !== 'object' || Array.isArray(value)) throw new Error('Invalid Script contract.')
  const fields = value as Record<string, unknown>
  if (Object.keys(fields).some(key => !keys.includes(key)) || keys.some(key => !Array.isArray(fields[key]))) throw new Error('Invalid Script contract fields.')
  return { parameters: fields.parameters, outputs: fields.outputs, requiredModules: fields.requiredModules,
    requiredRunnerCapabilities: fields.requiredRunnerCapabilities } as ScriptContract
}
