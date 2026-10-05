import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import AssessmentApplicableArtifacts from '../../src/features/assessments/components/workspace/AssessmentApplicableArtifacts'
import { assertArtimationAccessibility } from './accessibility'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'; const assessment = '20000000-0000-0000-0000-000000000001'; const artifact = '30000000-0000-0000-0000-000000000001'
const item = { artifactId: artifact, name: 'Applicable uncollected Artifact', ownerOrganizationId: target, artifactType: 'Configuration', collectionMethod: 'Automatic', currentFinalizedVersionId: null, currentVersionId: null, objectiveMappingCount: 2, isArchived: false, isDeleted: false }
const inventory = { items: [item], totalCount: 1, page: 1, pageSize: 25 }
const session: ArtySessionValue = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions: [P.artifactView,P.assessmentView,P.artifactUpload,P.artimationAutomationView] }, account: null, workspaces: [], workspaceSessionKey: 'assessment-artifacts', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
let root: Root | null = null; let host: HTMLDivElement | null = null; const reloaded = vi.fn(async () => {})
function tree(current = session, ids: string[] = []) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline/><ArtySessionContext.Provider value={current}><MemoryRouter><AssessmentApplicableArtifacts organizationId={target} assessmentId={assessment} associatedIds={ids} onAssociated={reloaded}/></MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(current = session, ids: string[] = []) { Object.assign(globalThis,{IS_REACT_ACT_ENVIRONMENT:true}); host=document.createElement('div');document.body.append(host);root=createRoot(host);await act(async()=>root!.render(tree(current,ids))) }
beforeEach(()=>{vi.clearAllMocks();transport.get.mockResolvedValue({data:inventory});transport.post.mockResolvedValue({data:{artifactId:artifact,assessmentId:assessment}})})
afterEach(async()=>{try{await assertArtimationAccessibility(document.body)}finally{await act(async()=>root?.unmount());host?.remove();root=null;host=null;vi.resetAllMocks();await page.viewport(1440,900)}})
it('includes uncollected applicable Artifacts and derives associations only after explicit confirmation',async()=>{
 await render();await expect.element(page.getByText('Not collected',{exact:true})).toBeVisible()
 expect(transport.get.mock.calls[0][1].params.get('applicableAssessmentId')).toBe(assessment);expect(transport.post).not.toHaveBeenCalled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Associate '+item.name,exact:true})))
 await expect.element(page.getByRole('dialog')).toBeVisible();expect(transport.post).not.toHaveBeenCalled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Associate Artifact',exact:true})))
 await expect.poll(()=>reloaded.mock.calls.length).toBe(1)
 expect(transport.post.mock.calls[0][1]).toEqual({artifactVersionId:null,assessmentFrameworkNodeIds:[],linkReason:'Linked from Assessment Artifacts / Evidence workspace.'})
 expect(transport.post.mock.calls[0][2].signal).toBeInstanceOf(AbortSignal)
})
it('hides unauthorized mutations and avoids requests when Assessment view is missing',async()=>{
 await render({...session,context:{...session.context!,permissions:[P.artifactView,P.assessmentView]}})
 await expect.element(page.getByText('Not collected',{exact:true})).toBeVisible()
 await expect.element(page.getByRole('button',{name:'Associate '+item.name,exact:true})).not.toBeInTheDocument()
 await expect.element(page.getByRole('link',{name:'Configure automation'})).not.toBeInTheDocument()
 const count=transport.get.mock.calls.length;await act(async()=>root!.render(tree({...session,context:{...session.context!,permissions:[P.artifactView]}})))
 expect(transport.get.mock.calls.length).toBe(count);expect(document.body.textContent).not.toContain(item.name)
})
it('aborts stale Target reads and rejects foreign-owner payloads',async()=>{
 let settle!:(value:unknown)=>void;transport.get.mockImplementation(()=>new Promise(done=>{settle=done}));await render()
 const signal=transport.get.mock.calls[0][1].signal
 await act(async()=>root!.render(tree({...session,workspaceSessionKey:'changed',context:{...session.context!,targetOrganizationId:'foreign'}})))
 await act(async()=>settle({data:inventory}));expect(signal.aborted).toBe(true);expect(document.body.textContent).not.toContain(item.name)
 transport.get.mockResolvedValue({data:{...inventory,items:[{...item,ownerOrganizationId:'foreign'}]}});await act(async()=>root!.render(tree()))
 await expect.element(page.getByRole('alert')).toBeVisible();expect(document.body.textContent).not.toContain(item.name)
})
it('keeps empty and associated states honest and fits all required widths',async()=>{
 await render(session,[artifact]);await expect.element(page.getByText('Associated',{exact:true})).toBeVisible()
 await expect.element(page.getByRole('button',{name:'Associate '+item.name,exact:true})).not.toBeInTheDocument()
 for(const width of [1366,1920,2560,1024,390]){await act(async()=>{await page.viewport(width,900);await new Promise<void>(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done())))});expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width+1)}
 transport.get.mockResolvedValue({data:{...inventory,items:[],totalCount:0}});await act(async()=>userEvent.click(page.getByRole('button',{name:'Refresh applicable Artifacts'})))
 await expect.element(page.getByText('No active Artifacts match the current Assessment framework mappings and applicability. Review the Artifact mappings and Assessment scope.')).toBeVisible()
})
it('does not refresh a new workspace from a late association receipt',async()=>{
 let settle!:(value:unknown)=>void;transport.post.mockImplementation(()=>new Promise(done=>{settle=done}));await render()
 await expect.element(page.getByText('Not collected',{exact:true})).toBeVisible();await act(async()=>userEvent.click(page.getByRole('button',{name:'Associate '+item.name,exact:true})));await act(async()=>userEvent.click(page.getByRole('button',{name:'Associate Artifact',exact:true})))
 const signal=transport.post.mock.calls[0][2].signal
 await act(async()=>root!.render(tree({...session,workspaceSessionKey:'changed',context:{...session.context!,targetOrganizationId:'foreign'}})))
 await act(async()=>settle({data:{artifactId:artifact,assessmentId:assessment}}));expect(signal.aborted).toBe(true);expect(reloaded).not.toHaveBeenCalled()
})