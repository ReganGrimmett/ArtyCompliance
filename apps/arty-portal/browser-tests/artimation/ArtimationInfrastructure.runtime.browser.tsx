import { act } from 'react'
import { createRoot,type Root } from 'react-dom/client'
import { afterEach,beforeEach,expect,it,vi } from 'vitest'
import { page,userEvent } from 'vitest/browser'
import { CssBaseline,ThemeProvider } from '@mui/material'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext,type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationInfrastructurePanel from '../../src/features/artimation/ArtimationInfrastructurePanel'
import { assertArtimationAccessibility } from './accessibility'
const transport=vi.hoisted(()=>({get:vi.fn(),post:vi.fn()}))
vi.mock('../../src/services/api/client',()=>({apiClient:transport}))
const target='10000000-0000-0000-0000-000000000001'
const plan={targetOrganizationId:target,profile:'ARTY development host',canDeploy:true,requirements:[{name:'Administrator consent',state:'ACTION REQUIRED',detail:'Certificate workload identity and ARTY role'}]}
const receipt={targetOrganizationId:target,deploymentId:'deployment',state:'Initializing',failureCode:null,updatedAtUtc:'2026-10-05T12:00:00Z'}
const identityInventory={targetOrganizationId:target,hasCollision:false,summary:'Microsoft collector Connections and Artimation runner workloads use separate recorded identities.',items:[{kind:'CollectorConnection',name:'Arty Compliance Collector - Arty Tenant Test',directoryTenantId:'directory',applicationId:null,servicePrincipalObjectId:'collector-principal',status:'Approved'}]}
function respond(deployment?:typeof receipt,owner=target){transport.get.mockImplementation(async(url:string)=>url.endsWith('/identity-inventory')?{data:{...identityInventory,targetOrganizationId:owner}}:deployment?{data:deployment}:{status:204})}
let root:Root|null=null;let host:HTMLDivElement|null=null
function session(permissions=Object.values(P),owner=target,delegated=false):ArtySessionValue {
 return {account:null,context:{organizationId:owner,organizationName:'Target',targetOrganizationId:owner,targetOrganizationName:'Target',actorOrganizationId:delegated?'provider':owner,actorOrganizationName:'Actor',role:'Member',accessPath:delegated?'ProviderDelegated':'DirectMember',accessGrantId:delegated?'grant':null,designation:null,token:'synthetic',permissions},workspaceSessionKey:`session-${owner}`,preferredWorkspaceKey:null,workspaces:[],initializing:false,busy:false,error:null,signIn:async()=>{},selectWorkspace:async()=>{},chooseWorkspace:()=>{},signOut:async()=>{},clearError:()=>{}}
}
async function render(value=session()){
 Object.assign(globalThis,{IS_REACT_ACT_ENVIRONMENT:true});if(!host){host=document.createElement('div');document.body.append(host);root=createRoot(host)}
 await act(async()=>root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline/><ArtySessionContext.Provider value={value}><ArtimationInfrastructurePanel/></ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(()=>{respond();transport.post.mockResolvedValue({data:plan})})
afterEach(async()=>{try{if(host)await assertArtimationAccessibility(host)}finally{await act(async()=>root?.unmount());host?.remove();root=null;host=null;vi.resetAllMocks()}})
it('requires direct Target Runner administration and deployment viewing',async()=>{
 await render(session(Object.values(P),target,true));expect(transport.get).not.toHaveBeenCalled()
 await render(session([P.artimationRunnerAdmin]));expect(transport.get).not.toHaveBeenCalled();expect(document.body.textContent).not.toContain('Deploy Artimation infrastructure')
})
it('requires readiness and explicit review before bounded deployment and actual configuration test',async()=>{
 await render();await expect.element(page.getByRole('button',{name:'Review deployment'})).toBeDisabled()
 await expect.element(page.getByText(/Arty Compliance Collector - Arty Tenant Test/)).toBeVisible()
 expect(document.body.textContent).not.toContain('collector-principal')
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Check readiness'})))
 await expect.element(page.getByText('Deployment profile: ARTY development host')).toBeVisible()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Review deployment'})))
 await expect.element(page.getByRole('dialog')).toBeVisible();expect(transport.post.mock.calls.length).toBe(1)
 transport.post.mockResolvedValueOnce({data:receipt})
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Deploy infrastructure',exact:true})))
 await expect.element(page.getByText('Persisted deployment: Initializing')).toBeVisible();expect(document.body.textContent).not.toContain('Configuration verified')
 await expect.element(page.getByRole('dialog')).not.toBeInTheDocument()
 transport.post.mockResolvedValueOnce({data:{...receipt,state:'Active'}})
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Test configuration'})))
 await expect.element(page.getByText('Persisted deployment: Configuration verified')).toBeVisible()
})
it('prevents storage deployment without Storage management and invalidates a changed plan',async()=>{
 await render(session([P.artimationRunnerAdmin,P.deploymentView,P.deploymentManage]))
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Check readiness'})))
 await expect.element(page.getByText('Deployment profile: ARTY development host')).toBeVisible()
 await expect.element(page.getByRole('button',{name:'Review deployment'})).toBeDisabled()
 await act(async()=>userEvent.click(page.getByRole('checkbox',{name:'ARTY-managed evidence storage'})))
 await expect.element(page.getByRole('button',{name:'Review deployment'})).toBeDisabled()
})
it('aborts late readiness on organization switch without offering its deployment',async()=>{
 let release!:(value:unknown)=>void;transport.post.mockImplementationOnce(()=>new Promise(resolve=>{release=resolve}))
 await render();await act(async()=>userEvent.click(page.getByRole('button',{name:'Check readiness'})))
 await expect.poll(()=>transport.post.mock.calls.length).toBe(1);const signal=transport.post.mock.calls[0][2].signal as AbortSignal
 await render(session(Object.values(P),'other-target'));expect(signal.aborted).toBe(true)
 await act(async()=>release({data:plan}));expect(document.body.textContent).not.toContain('ARTY development host')
 await expect.element(page.getByRole('button',{name:'Review deployment'})).toBeDisabled()
})
it('retains initialized state after failed configuration validation without false success',async()=>{
 respond(receipt);await render();await expect.element(page.getByText('Persisted deployment: Initializing')).toBeVisible()
 transport.post.mockRejectedValue(new Error('No heartbeat'))
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Test configuration'})))
 await expect.element(page.getByText(/Configuration verification did not pass/)).toBeVisible();expect(document.body.textContent).not.toContain('Configuration verified')
})
const releasePlan={targetOrganizationId:target,deploymentId:'deployment',runnerType:'Web',runnerCount:2,currentVersion:'1.0',releaseVersion:'2.0',canUpdate:true,reviewFingerprint:'a'.repeat(64),requirements:[{name:'Stopped and idle runner',state:'READY',detail:'Exclusive idle state; existing identity retained'}]}
it('requires release readiness and explicit review then reports fresh verification required',async()=>{
 respond({...receipt,state:'Active'});await render()
 await expect.element(page.getByRole('button',{name:'Check Browser runner release'})).toBeVisible()
 transport.post.mockResolvedValueOnce({data:releasePlan})
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Check Browser runner release'})))
 await expect.element(page.getByRole('button',{name:'Review runner update'})).toBeEnabled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Review runner update'})))
 await expect.element(page.getByRole('dialog')).toBeVisible();expect(transport.post.mock.calls.length).toBe(1)
 transport.post.mockResolvedValueOnce({data:{...receipt,state:'Active',requiresConfigurationVerification:true}})
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Update idle runners',exact:true})))
 await expect.element(page.getByText('Persisted deployment: Runner verification required')).toBeVisible()
 await expect.element(page.getByText(/The runner release was installed/)).toBeVisible()
 expect(transport.post.mock.calls[1][1]).toEqual({runnerType:'Web',reviewFingerprint:'a'.repeat(64)})
})
it('blocks operating runner release and retains verification requirement after reload',async()=>{
 respond({...receipt,state:'Active',requiresConfigurationVerification:true});await render()
 await expect.element(page.getByText('Persisted deployment: Runner verification required')).toBeVisible()
 transport.post.mockResolvedValueOnce({data:{...releasePlan,canUpdate:false,requirements:[{name:'Stopped and idle runner',state:'BLOCKED',detail:'Unresolved durable state is preserved'}]}})
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Check Browser runner release'})))
 await expect.element(page.getByRole('button',{name:'Review runner update'})).toBeDisabled()
 expect(transport.post.mock.calls.length).toBe(1)
})
it('late runner release review is aborted on organization switch',async()=>{
 respond({...receipt,state:'Active'});await render();await expect.element(page.getByRole('button',{name:'Check Browser runner release'})).toBeVisible()
 let resolve!:(value:unknown)=>void;transport.post.mockImplementationOnce(()=>new Promise(done=>{resolve=done}))
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Check Browser runner release'})))
 await expect.poll(()=>transport.post.mock.calls.length).toBe(1);const signal=transport.post.mock.calls[0][2].signal as AbortSignal
 respond(undefined,'other-target');await render(session(Object.values(P),'other-target'));expect(signal.aborted).toBe(true)
 await act(async()=>resolve({data:releasePlan}));expect(document.body.textContent).not.toContain('Runner release: 1.0')
})