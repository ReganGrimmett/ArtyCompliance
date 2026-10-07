import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationCollectAction from '../../src/features/artimation/ArtimationCollectAction'
import { assertArtimationAccessibility } from './accessibility'
const transport=vi.hoisted(()=>({get:vi.fn(),post:vi.fn()}));vi.mock('../../src/services/api/client',()=>({apiClient:transport}))
const target='target';const artifact='artifact'
const choices={targetOrganizationId:target,item:{artifactId:artifact,name:'Conditional Access Policy',collectionMethod:'Automatic',available:true,unavailableReason:null,latestEvidence:null},assessments:[]}
const receipt={admissionId:'receipt',wasReplay:false,job:{id:'job',executionId:'execution',targetOrganizationId:target,assessmentId:null,state:'Queued'}}
const session:ArtySessionValue={context:{organizationId:target,organizationName:'Target',targetOrganizationId:target,targetOrganizationName:'Target',actorOrganizationId:target,actorOrganizationName:'Target',role:'Owner',accessPath:'DirectMember',accessGrantId:null,designation:null,token:'test-only',permissions:[P.artifactView,P.artimationAutomationView,P.artimationConnectionView,P.artimationCollect,P.artimationRunsView]},account:null,workspaces:[],workspaceSessionKey:'artifact-collection',preferredWorkspaceKey:null,initializing:false,busy:false,error:null,signIn:async()=>{},selectWorkspace:async()=>{},chooseWorkspace:()=>{},signOut:async()=>{},clearError:()=>{}}
let root:Root|null=null;let host:HTMLDivElement|null=null
function tree(current=session){return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline/><ArtySessionContext.Provider value={current}><MemoryRouter><ArtimationCollectAction artifactId={artifact} expectedTargetOrganizationId={target} definitionId="old-definition" versionId="old-version"/></MemoryRouter></ArtySessionContext.Provider></ThemeProvider>}
async function render(current=session){Object.assign(globalThis,{IS_REACT_ACT_ENVIRONMENT:true});host=document.createElement('div');document.body.append(host);root=createRoot(host);await act(async()=>root!.render(tree(current)))}
beforeEach(()=>{vi.clearAllMocks();transport.get.mockResolvedValue({data:choices});transport.post.mockResolvedValue({data:receipt})})
afterEach(async()=>{try{await assertArtimationAccessibility(document.body)}finally{await act(async()=>root?.unmount());host?.remove();root=null;host=null;vi.resetAllMocks();await page.viewport(1440,900)}})
it('Artifact Run Now confirms saved server defaults without technical configuration or automatic admission',async()=>{
 await render();await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByRole('heading',{name:'Conditional Access Policy'})).toBeVisible();expect(transport.post).not.toHaveBeenCalled()
 await expect.element(page.getByRole('textbox',{name:'Runtime variables (JSON)'})).not.toBeInTheDocument()
 await expect.element(page.getByRole('combobox',{name:'Collection Connection'})).not.toBeInTheDocument()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})))
 await expect.element(page.getByText(/Initial admission state: Queued/)).toBeVisible()
 expect(transport.post.mock.calls[0][0]).toBe(`/api/organizations/${target}/artifacts/library/${artifact}/automation-ui/collect`)
 expect(Object.keys(transport.post.mock.calls[0][1]).sort()).toEqual(['assessmentId','idempotencyKey']);expect(transport.post.mock.calls[0][1].assessmentId).toBeNull()
})
it('unconfigured Artifact collection stays unavailable and points to canonical Automation settings',async()=>{
 transport.get.mockResolvedValue({data:{...choices,item:{...choices.item,available:false,unavailableReason:'Choose a collection Connection.'}}})
 await render();await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByRole('link',{name:'Configure Automation'})).toBeVisible()
 await expect.element(page.getByRole('button',{name:'Confirm collection'})).toBeDisabled();expect(transport.post).not.toHaveBeenCalled()
})
it('uncertain Artifact admission retains its original key across retries',async()=>{
 transport.post.mockRejectedValueOnce(new Error('Unverified result'));await render()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})));await expect.element(page.getByRole('heading',{name:'Conditional Access Policy'})).toBeVisible()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})));await expect.element(page.getByRole('button',{name:'Retry original collection'})).toBeVisible()
 const original=transport.post.mock.calls[0][1];await act(async()=>userEvent.click(page.getByRole('button',{name:'Retry original collection'})))
 await expect.poll(()=>transport.post.mock.calls.length).toBe(2);expect(transport.post.mock.calls[1][1]).toEqual(original)
})
it('permission denial and organization switching suppress Artifact collection and stale context',async()=>{
 await render({...session,context:{...session.context!,permissions:[]}});expect(transport.get).not.toHaveBeenCalled()
 await expect.element(page.getByRole('button',{name:'Run Now'})).not.toBeInTheDocument()
 await act(async()=>root!.render(tree(session)));await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByRole('heading',{name:'Conditional Access Policy'})).toBeVisible()
 await act(async()=>root!.render(tree({...session,workspaceSessionKey:'other',context:{...session.context!,targetOrganizationId:'other'}})))
 await expect.element(page.getByRole('dialog')).not.toBeInTheDocument();expect(transport.post).not.toHaveBeenCalled()
})
it('rejects a receipt tied to an unexpected Assessment instead of displaying false success',async()=>{
 transport.post.mockResolvedValue({data:{...receipt,job:{...receipt.job,assessmentId:'foreign-assessment'}}});await render()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})));await expect.element(page.getByRole('heading',{name:'Conditional Access Policy'})).toBeVisible()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})));await expect.element(page.getByRole('button',{name:'Retry original collection'})).toBeVisible()
 expect(document.body.textContent).not.toContain('Initial admission state: Queued')
})