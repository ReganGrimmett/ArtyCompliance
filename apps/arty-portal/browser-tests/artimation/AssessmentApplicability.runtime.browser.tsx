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
const noEvidence = { targetOrganizationId: target, assessmentId: assessment, items: [{ artifactId: artifact, name: item.name, collectionMethod: 'Automatic', available: true, unavailableReason: null, latestEvidence: null }] }
const session: ArtySessionValue = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions: [P.artifactView,P.assessmentView,P.artifactUpload,P.artifactDownload,P.artimationAutomationView,P.artimationConnectionView,P.artimationCollect,P.artimationBulkCollect,P.artimationRunsView] }, account: null, workspaces: [], workspaceSessionKey: 'assessment-artifacts', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
let root: Root | null = null; let host: HTMLDivElement | null = null; const reloaded = vi.fn(async () => {})
let currentInventory = inventory; let currentCollection = noEvidence
function tree(current = session, ids: string[] = [], evidenceRevision = 0) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline/><ArtySessionContext.Provider value={current}><MemoryRouter><AssessmentApplicableArtifacts organizationId={target} assessmentId={assessment} associatedIds={ids} evidenceRevision={evidenceRevision} onAssociated={reloaded}/></MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(current = session, ids: string[] = []) { Object.assign(globalThis,{IS_REACT_ACT_ENVIRONMENT:true}); host=document.createElement('div');document.body.append(host);root=createRoot(host);await act(async()=>root!.render(tree(current,ids))) }
function installReads(){transport.get.mockImplementation(async(url:string)=>url.endsWith('/artimation-collection/evidence-status')?{data:currentCollection}:{data:currentInventory})}
beforeEach(()=>{vi.clearAllMocks();currentInventory=inventory;currentCollection=noEvidence;installReads();transport.post.mockResolvedValue({data:{artifactId:artifact,assessmentId:assessment}})})
afterEach(async()=>{try{await assertArtimationAccessibility(document.body)}finally{await act(async()=>root?.unmount());host?.remove();root=null;host=null;vi.restoreAllMocks();vi.unstubAllGlobals();await page.viewport(1440,900)}})
it('includes uncollected applicable Artifacts and derives associations only after explicit confirmation',async()=>{
 await render();await expect.element(page.getByText('Not collected for this Assessment',{exact:true})).toBeVisible()
 const inventoryCall=transport.get.mock.calls.find(([url])=>String(url).endsWith('/artifacts/library'))!;expect(inventoryCall[1].params.get('applicableAssessmentId')).toBe(assessment);expect(transport.post).not.toHaveBeenCalled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Associate '+item.name,exact:true})))
 await expect.element(page.getByRole('dialog')).toBeVisible();expect(transport.post).not.toHaveBeenCalled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Associate Artifact',exact:true})))
 await expect.poll(()=>reloaded.mock.calls.length).toBe(1)
 expect(transport.post.mock.calls[0][1]).toEqual({artifactVersionId:null,assessmentFrameworkNodeIds:[],linkReason:'Linked from Assessment Artifacts / Evidence workspace.'})
 expect(transport.post.mock.calls[0][2].signal).toBeInstanceOf(AbortSignal)
})
it('shows exact Assessment evidence in-page and labels history and PNG download actions accurately',async()=>{
 const bytes=new TextEncoder().encode('assessment evidence image');const digest=await crypto.subtle.digest('SHA-256',bytes);const sha256=Array.from(new Uint8Array(digest)).map(value=>value.toString(16).padStart(2,'0')).join('')
 currentCollection={...noEvidence,items:[{...noEvidence.items[0],latestEvidence:{artifactVersionId:'version-released',versionNumber:4,storageState:'Released',fileName:'conditional-access.png',contentType:'image/png',collectedAtUtc:'2026-10-07T20:00:00Z',downloadAvailable:true,downloadUnavailableReason:null}}]}
 transport.post.mockImplementation(async(url:string)=>url.endsWith('/download-authorization')?{data:{downloadUri:'https://storage.example/evidence',expiresAtUtc:'2099-10-07T20:00:00Z',requiredHeaders:{'x-evidence':'authorized'},fileName:'conditional-access.png',contentType:'image/png',fileSizeBytes:bytes.byteLength,sha256Hash:sha256}}:{data:{artifactId:artifact,assessmentId:assessment}})
 vi.stubGlobal('fetch',vi.fn().mockResolvedValue(new Response(bytes,{status:200,headers:{'content-type':'image/png'}})));vi.spyOn(URL,'createObjectURL').mockReturnValue('blob:assessment-evidence');vi.spyOn(URL,'revokeObjectURL').mockImplementation(()=>undefined)
 await render(session,[artifact]);await expect.element(page.getByText('Collected · Available',{exact:true})).toBeVisible();await expect.element(page.getByText('Version 4 · conditional-access.png',{exact:true})).toBeVisible()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'View',exact:true})));await expect.element(page.getByRole('dialog')).toBeVisible();await expect.element(page.getByRole('heading',{name:'Applicable uncollected Artifact · Evidence version 4'})).toBeVisible();expect(page.getByRole('img',{name:'Applicable uncollected Artifact evidence version 4'}).element().getAttribute('src')).toBe('blob:assessment-evidence')
 expect(transport.post.mock.calls.find(([url])=>String(url).endsWith('/download-authorization'))?.[2].signal).toBeInstanceOf(AbortSignal);expect(vi.mocked(fetch).mock.calls[0][1]?.headers).toEqual({'x-evidence':'authorized'})
 const imageLink=page.getByRole('link',{name:'Open image in new tab'});expect(imageLink.element().getAttribute('href')).toBe('blob:assessment-evidence');expect(imageLink.element().getAttribute('target')).toBe('_blank')
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Close view'})))
 const history=page.getByRole('link',{name:'Evidence history'});await expect.element(history).toBeVisible();expect(history.element().getAttribute('href')).toContain('versionId=version-released')
 const opened=page.getByRole('link',{name:'Open history in new tab'});await expect.element(opened).toBeVisible();expect(opened.element().getAttribute('target')).toBe('_blank')
 await expect.element(page.getByRole('button',{name:'Download PNG'})).toBeEnabled();await expect.element(page.getByRole('button',{name:'Collect with Artimation'})).toBeVisible()
})
it('hides unauthorized mutations and avoids requests when Assessment view is missing',async()=>{
 await render({...session,context:{...session.context!,permissions:[P.artifactView,P.assessmentView]}})
 await expect.element(page.getByText('Not collected for this Assessment',{exact:true})).toBeVisible()
 await expect.element(page.getByRole('button',{name:'Associate '+item.name,exact:true})).not.toBeInTheDocument()
 await expect.element(page.getByRole('link',{name:'Automation'})).not.toBeInTheDocument()
 const count=transport.get.mock.calls.length;await act(async()=>root!.render(tree({...session,context:{...session.context!,permissions:[P.artifactView]}})))
 expect(transport.get.mock.calls.length).toBe(count);expect(document.body.textContent).not.toContain(item.name)
})
it('aborts stale Target reads and rejects foreign-owner payloads',async()=>{
 const settles:((value:unknown)=>void)[]=[];transport.get.mockImplementation(()=>new Promise(done=>{settles.push(done)}));await render()
 const signals=transport.get.mock.calls.map(call=>call[1].signal as AbortSignal)
 await act(async()=>root!.render(tree({...session,workspaceSessionKey:'changed',context:{...session.context!,targetOrganizationId:'foreign'}})))
 await act(async()=>{settles[0]({data:inventory});settles[1]({data:noEvidence})});expect(signals.every(signal=>signal.aborted)).toBe(true);expect(document.body.textContent).not.toContain(item.name)
 currentInventory={...inventory,items:[{...item,ownerOrganizationId:'foreign'}]};installReads();await act(async()=>root!.render(tree()))
 await expect.element(page.getByRole('alert')).toBeVisible();expect(document.body.textContent).not.toContain(item.name)
})
it('keeps empty and associated states honest and fits all required widths',async()=>{
 await render(session,[artifact]);await expect.element(page.getByText('Associated',{exact:true})).toBeVisible()
 await expect.element(page.getByRole('button',{name:'Associate '+item.name,exact:true})).not.toBeInTheDocument()
 for(const width of [1366,1920,2560,1024,390]){await act(async()=>{await page.viewport(width,900);await new Promise<void>(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done())))});expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width+1)}
 currentInventory={...inventory,items:[],totalCount:0};currentCollection={...noEvidence,items:[]};await act(async()=>userEvent.click(page.getByRole('button',{name:'Refresh evidence status'})))
 await expect.element(page.getByText('No active Artifacts match the current Assessment framework mappings and applicability. Review the Artifact mappings and Assessment scope.')).toBeVisible()
})
it('does not refresh a new workspace from a late association receipt',async()=>{
 let settle!:(value:unknown)=>void;transport.post.mockImplementation(()=>new Promise(done=>{settle=done}));await render()
 await expect.element(page.getByText('Not collected for this Assessment',{exact:true})).toBeVisible();await act(async()=>userEvent.click(page.getByRole('button',{name:'Associate '+item.name,exact:true})));await act(async()=>userEvent.click(page.getByRole('button',{name:'Associate Artifact',exact:true})))
 const signal=transport.post.mock.calls[0][2].signal
 await act(async()=>root!.render(tree({...session,workspaceSessionKey:'changed',context:{...session.context!,targetOrganizationId:'foreign'}})))
 await act(async()=>settle({data:{artifactId:artifact,assessmentId:assessment}}));expect(signal.aborted).toBe(true);expect(reloaded).not.toHaveBeenCalled()
})

it('aborts a late evidence authorization before downloading after an organization switch',async()=>{
 currentCollection={...noEvidence,items:[{...noEvidence.items[0],latestEvidence:{artifactVersionId:'version-released',versionNumber:4,storageState:'Released',fileName:'conditional-access.png',contentType:'image/png',collectedAtUtc:'2026-10-07T20:00:00Z',downloadAvailable:true,downloadUnavailableReason:null}}]}
 let settle!:(value:unknown)=>void;transport.post.mockImplementation(()=>new Promise(done=>{settle=done}));vi.stubGlobal('fetch',vi.fn())
 await render(session,[artifact]);await expect.element(page.getByRole('button',{name:'Download PNG'})).toBeEnabled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Download PNG'})))
 const signal=transport.post.mock.calls[0][2].signal as AbortSignal
 await act(async()=>root!.render(tree({...session,workspaceSessionKey:'changed',context:{...session.context!,targetOrganizationId:'foreign'}})))
 await act(async()=>settle({data:{downloadUri:'https://storage.example/evidence',expiresAtUtc:'2099-10-07T20:00:00Z',requiredHeaders:{},fileName:'conditional-access.png',contentType:'image/png',fileSizeBytes:1,sha256Hash:'a'.repeat(64)}}))
 expect(signal.aborted).toBe(true);expect(fetch).not.toHaveBeenCalled()
})
it('refreshes evidence after a parent batch settles without losing the current filters',async()=>{
 await render(session,[artifact]);await expect.element(page.getByText('Not collected for this Assessment',{exact:true})).toBeVisible()
 await act(async()=>userEvent.fill(page.getByRole('textbox',{name:'Search applicable Artifacts'}),'Applicable'))
 currentCollection={...noEvidence,items:[{...noEvidence.items[0],latestEvidence:{artifactVersionId:'new-version',versionNumber:5,storageState:'Released',fileName:'new-capture.png',contentType:'image/png',collectedAtUtc:'2026-10-09T20:00:00Z',downloadAvailable:true,downloadUnavailableReason:null}}]}
 await act(async()=>root!.render(tree(session,[artifact],1)))
 await expect.element(page.getByText('Collected · Available',{exact:true})).toBeVisible()
 await expect.element(page.getByText('Version 5 · new-capture.png',{exact:true})).toBeVisible()
 await expect.element(page.getByRole('textbox',{name:'Search applicable Artifacts'})).toHaveValue('Applicable')
})
