import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import AssessmentArtimationCollectAction from '../../src/features/artimation/AssessmentArtimationCollectAction'
import { assertArtimationAccessibility } from './accessibility'
const transport=vi.hoisted(()=>({get:vi.fn(),post:vi.fn()}));vi.mock('../../src/services/api/client',()=>({apiClient:transport}))
const target='target';const assessment='assessment';const first='artifact-one';const second='artifact-two'
const choices={targetOrganizationId:target,assessmentId:assessment,items:[{artifactId:first,name:'Conditional Access Policy',collectionMethod:'Automatic',available:true,unavailableReason:null,latestEvidence:null},{artifactId:second,name:'Second configured Artifact',collectionMethod:'Automatic',available:true,unavailableReason:null,latestEvidence:null},{artifactId:'blocked',name:'Unconfigured Artifact',collectionMethod:'Automatic',available:false,unavailableReason:'Publish this Artifact automation before collecting.',latestEvidence:null}]}
const session:ArtySessionValue={context:{organizationId:target,organizationName:'Target',targetOrganizationId:target,targetOrganizationName:'Target',actorOrganizationId:target,actorOrganizationName:'Target',role:'Owner',accessPath:'DirectMember',accessGrantId:null,designation:null,token:'test-only',permissions:[P.artifactView,P.assessmentView,P.artimationCollect,P.artimationAutomationView,P.artimationConnectionView,P.artimationBulkCollect,P.artimationRunsView]},account:null,workspaces:[],workspaceSessionKey:'collection',preferredWorkspaceKey:null,initializing:false,busy:false,error:null,signIn:async()=>{},selectWorkspace:async()=>{},chooseWorkspace:()=>{},signOut:async()=>{},clearError:()=>{}}
let root:Root|null=null;let host:HTMLDivElement|null=null
function tree(current=session,artifactId?:string){return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline/><ArtySessionContext.Provider value={current}><MemoryRouter><AssessmentArtimationCollectAction assessmentId={assessment} organizationId={target} artifactId={artifactId}/></MemoryRouter></ArtySessionContext.Provider></ThemeProvider>}
async function render(current=session,artifactId?:string){Object.assign(globalThis,{IS_REACT_ACT_ENVIRONMENT:true});host=document.createElement('div');document.body.append(host);root=createRoot(host);await act(async()=>root!.render(tree(current,artifactId)))}
 beforeEach(()=>{vi.clearAllMocks();transport.get.mockResolvedValue({data:choices});transport.post.mockImplementation(async(_url,body)=>({data:{targetOrganizationId:target,assessmentId:assessment,collectionSessionId:null,authenticationReuseEnabled:false,sessionExpiresAtUtc:null,items:body.artifactIds.map((id:string)=>({artifactId:id,failureCode:null,admission:{admissionId:'receipt-'+id,wasReplay:false,job:{id:'job-'+id,executionId:'execution-'+id,targetOrganizationId:target,assessmentId:assessment,state:'Queued'}}}))}}))})
afterEach(async()=>{try{await assertArtimationAccessibility(document.body)}finally{await act(async()=>root?.unmount());host?.remove();root=null;host=null;vi.resetAllMocks();await page.viewport(1440,900)}})
it('requires explicit selection and confirmation and sends only Artifact identifiers',async()=>{
 await render();await act(async()=>userEvent.click(page.getByRole('button',{name:'Collect Now',exact:true})))
 await expect.element(page.getByRole('checkbox',{name:'Conditional Access Policy'})).toBeVisible();expect(transport.post).not.toHaveBeenCalled()
 await expect.element(page.getByRole('button',{name:'Confirm collection'})).toBeDisabled()
 await act(async()=>userEvent.click(page.getByRole('checkbox',{name:'Conditional Access Policy'})))
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})))
 await expect.poll(()=>transport.post.mock.calls.length).toBe(1)
 expect(Object.keys(transport.post.mock.calls[0][1]).sort()).toEqual(['artifactIds','idempotencyKey']);expect(transport.post.mock.calls[0][1].artifactIds).toEqual([first])
 await expect.element(page.getByRole('link',{name:'View live run'})).toBeVisible()
 await expect.element(page.getByRole('textbox',{name:'Runtime variables (JSON)'})).not.toBeInTheDocument()
})
it('row action preselects exactly its Artifact and explicit all-available excludes blocked rows',async()=>{
 await render(session,first);await act(async()=>userEvent.click(page.getByRole('button',{name:'Collect with Artimation'})))
 await expect.element(page.getByRole('checkbox',{name:'Conditional Access Policy'})).toBeChecked();await expect.element(page.getByRole('checkbox',{name:'Second configured Artifact'})).not.toBeChecked()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Select all available Artifacts'})))
 await expect.element(page.getByRole('checkbox',{name:'Second configured Artifact'})).toBeChecked();await expect.element(page.getByRole('checkbox',{name:'Unconfigured Artifact'})).toBeDisabled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})));await expect.poll(()=>transport.post.mock.calls.length).toBe(1)
 expect(transport.post.mock.calls[0][1].artifactIds).toEqual([first,second])
})
it('retains the exact key and selected request after an uncertain admission outcome',async()=>{
 transport.post.mockRejectedValueOnce(new Error('Unverified result'));await render(session,first)
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Collect with Artimation'})));await expect.element(page.getByRole('checkbox',{name:'Conditional Access Policy'})).toBeChecked()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})));await expect.element(page.getByRole('button',{name:'Retry original collection'})).toBeVisible()
 const original=transport.post.mock.calls[0][1];await act(async()=>userEvent.click(page.getByRole('button',{name:'Retry original collection'})))
 await expect.poll(()=>transport.post.mock.calls.length).toBe(2);expect(transport.post.mock.calls[1][1]).toEqual(original)
})
it('permission denial and organization switch prevent collection and discard stale choices',async()=>{
 await render({...session,context:{...session.context!,permissions:[]}});expect(transport.get).not.toHaveBeenCalled();await expect.element(page.getByRole('button',{name:'Collect Now'})).not.toBeInTheDocument()
 await act(async()=>root!.render(tree(session)));await act(async()=>userEvent.click(page.getByRole('button',{name:'Collect Now'})))
 await expect.element(page.getByRole('checkbox',{name:'Conditional Access Policy'})).toBeVisible()
 await act(async()=>root!.render(tree({...session,context:{...session.context!,targetOrganizationId:'foreign'},workspaceSessionKey:'foreign'})))
 await expect.element(page.getByRole('dialog')).not.toBeInTheDocument();expect(transport.post).not.toHaveBeenCalled()
})
