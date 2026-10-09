import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationCollectionWatch from '../../src/features/artimation/ArtimationCollectionWatch'
import ArtifactArtimationCollectAction from '../../src/features/artimation/ArtifactArtimationCollectAction'
import AssessmentArtimationCollectAction from '../../src/features/artimation/AssessmentArtimationCollectAction'
import { assertArtimationAccessibility } from './accessibility'
const transport=vi.hoisted(()=>({get:vi.fn(),post:vi.fn()}));vi.mock('../../src/services/api/client',()=>({apiClient:transport}))
const target='target';const artifact='artifact';const assessment='assessment';const second='second'
const session:ArtySessionValue={context:{organizationId:target,organizationName:'Target',targetOrganizationId:target,targetOrganizationName:'Target',actorOrganizationId:target,actorOrganizationName:'Target',role:'Owner',accessPath:'DirectMember',accessGrantId:null,designation:null,token:'test-only',permissions:Object.values(P)},account:null,workspaces:[],workspaceSessionKey:'collection-watch',preferredWorkspaceKey:null,initializing:false,busy:false,error:null,signIn:async()=>{},selectWorkspace:async()=>{},chooseWorkspace:()=>{},signOut:async()=>{},clearError:()=>{}}
let root:Root|null=null;let host:HTMLDivElement|null=null;let state='Running';let evidenceState='Quarantined';let failures=false;let foreign=false;let watchedAssessment:string|null=null;let artifactAssessments:{assessmentId:string;name:string;status:string;available:boolean;unavailableReason:string|null}[]=[]
function run(id='job',origin=artifact){return {id,executionBindingId:'binding',executionId:'execution-'+id,correlationId:'correlation',targetOrganizationId:target,assessmentId:watchedAssessment,originArtifactId:origin,state,attemptCount:1,maxAttempts:3,concurrencyToken:'run-token',cancellationRequested:false}}
function observations(id='job',origin=artifact){return {targetOrganizationId:target,jobId:id,asOfUtc:new Date().toISOString(),state,
 summary:{originArtifactId:foreign?'foreign':origin,artifactName:origin===artifact?'Conditional Access Policy':'Second configured Artifact',artifactDefinitionId:'definition',artifactDefinitionVersionId:'version',recipeId:'recipe',recipeVersionId:'recipe-version',recipeName:'Governed Recipe',recipeVersionNumber:1,runnerInstanceId:'runner',nodeCount:3,runningNodeCount:state==='Running'?1:0,settledNodeCount:state==='Succeeded'?3:1,evidenceState:state==='Succeeded'?evidenceState:null,outputCount:null,completedOutputCount:null},
 nodes:{skip:0,take:100,totalCount:0,items:[]},attempts:{skip:0,take:25,totalCount:0,items:[]},provenance:null,transitions:null}}
function tree(current=session,mode='watch'){return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline/><ArtySessionContext.Provider value={current}><MemoryRouter>{mode==='artifact'?<ArtifactArtimationCollectAction artifactId={artifact} expectedTargetOrganizationId={target}/>:mode==='assessment'?<AssessmentArtimationCollectAction assessmentId={assessment} organizationId={target}/>:<ArtimationCollectionWatch runId="job" artifactId={artifact} organizationId={target}/>}</MemoryRouter></ArtySessionContext.Provider></ThemeProvider>}
async function render(current=session,mode='watch'){Object.assign(globalThis,{IS_REACT_ACT_ENVIRONMENT:true});host=document.createElement('div');document.body.append(host);root=createRoot(host);await act(async()=>root!.render(tree(current,mode)))}
beforeEach(()=>{vi.clearAllMocks();state='Running';evidenceState='Quarantined';failures=false;foreign=false;watchedAssessment=null;artifactAssessments=[];
 transport.get.mockImplementation(async(url:string)=>{
  if(failures)throw new Error('Unavailable');const parts=url.split('/');const id=parts.at(-1)==='operational-state'?parts.at(-2)!:parts.at(-1)!;const origin=id==='job-second'?second:artifact;
  if(url.endsWith('/operational-state'))return {data:observations(id,origin)};
  if(url.includes('/evidence/jobs/'))return {data:{targetOrganizationId:target,jobId:id,assessmentId:watchedAssessment,originArtifactId:origin,materializationId:'materialization',state:evidenceState,outputCount:1,completedOutputCount:1,completedAtUtc:new Date().toISOString(),outputs:[{outputId:'output',outputKey:'file',kind:'Screenshot',isPrimary:true,artifactId:origin,artifactVersionId:'evidence-version',completedAtUtc:new Date().toISOString()}]}};
  if(url.includes('/jobs/'))return {data:run(id,origin)};
  if(url.endsWith('/collect'))return {data:{targetOrganizationId:target,item:{artifactId:artifact,name:'Conditional Access Policy',collectionMethod:'Automatic',available:true,unavailableReason:null,latestEvidence:null},assessments:artifactAssessments}};
  if(url.endsWith('/artimation-collection'))return {data:{targetOrganizationId:target,assessmentId:assessment,items:[artifact,second].map(id=>({artifactId:id,name:id===artifact?'Conditional Access Policy':'Second configured Artifact',collectionMethod:'Automatic',available:true,unavailableReason:null,latestEvidence:null}))}};
  throw new Error('Unexpected test route')
 });
 transport.post.mockImplementation(async(url:string,body)=>url.endsWith('/collect')?{data:{admissionId:'admission',wasReplay:false,job:{...run(),assessmentId:body.assessmentId,state:'Queued'}}}:{data:{targetOrganizationId:target,assessmentId:assessment,collectionSessionId:'collection-session',authenticationReuseEnabled:true,sessionExpiresAtUtc:new Date(Date.now()+300000).toISOString(),items:body.artifactIds.map((id:string)=>({artifactId:id,failureCode:null,admission:{admissionId:'admission-'+id,wasReplay:false,job:{...run('job-'+id,id),state:'Queued'}}}))}})
})
afterEach(async()=>{try{await assertArtimationAccessibility(document.body)}finally{await act(async()=>root?.unmount());host?.remove();root=null;host=null;vi.resetAllMocks();await page.viewport(1440,900)}})
it('shows real run state and recorded step progress without technical setup or elapsed-time percentages',async()=>{
 await render();await expect.element(page.getByText('1 recorded steps settled · 1 running')).toBeVisible()
 await expect.element(page.getByRole('progressbar',{name:'Collection is active'})).toBeVisible()
 await expect.element(page.getByRole('link',{name:'Open run details'})).toBeVisible()
 expect(document.body.textContent).not.toContain('recipe-version');expect(document.body.textContent).not.toContain('run-token');expect(document.body.textContent).not.toMatch(/\d+%/)
})
it('automatically refreshes execution and distinguishes quarantined evidence from technical success',async()=>{
 await render();await expect.element(page.getByText('1 recorded steps settled · 1 running')).toBeVisible();state='Succeeded'
 await act(async()=>{await vi.waitFor(()=>expect(transport.get.mock.calls.some(([url])=>String(url).includes('/evidence/jobs/'))).toBe(true),{timeout:8000})})
 await expect.element(page.getByText(/1 of 1 evidence outputs materialized · Quarantined/)).toBeVisible()
 await expect.element(page.getByRole('progressbar')).not.toBeInTheDocument();expect(document.body.textContent).not.toContain('Accepted')
 const count=transport.get.mock.calls.length;await act(async()=>new Promise(resolve=>setTimeout(resolve,5100)));expect(transport.get.mock.calls.length).toBe(count)
})
it('retains an explicitly stale verified snapshot during an outage and permits a narrow refresh',async()=>{
 await render();await expect.element(page.getByText('1 recorded steps settled · 1 running')).toBeVisible();failures=true
 const before=transport.get.mock.calls.length
 await act(async()=>{await vi.waitFor(()=>expect(transport.get.mock.calls.length).toBeGreaterThan(before),{timeout:8000})})
 await expect.element(page.getByText('Live updates are unavailable. Showing the last verified status.')).toBeVisible()
 await expect.element(page.getByText('1 recorded steps settled · 1 running')).toBeVisible()
 failures=false;await act(async()=>userEvent.click(page.getByRole('button',{name:'Refresh collection progress'})))
 await expect.element(page.getByText('1 recorded steps settled · 1 running')).toBeVisible()
})
it('denies wrong Artifact observations and suppresses old organization state immediately',async()=>{
 foreign=true;await render();await expect.element(page.getByRole('region',{name:'Collection progress'})).toBeVisible();expect(document.body.textContent).not.toContain('Conditional Access Policy')
 foreign=false;await act(async()=>userEvent.click(page.getByRole('button',{name:'Refresh collection progress'})));await expect.element(page.getByText('Conditional Access Policy')).toBeVisible()
 await act(async()=>root!.render(tree({...session,workspaceSessionKey:'other',context:{...session.context!,targetOrganizationId:'other'}})))
 await expect.element(page.getByRole('region',{name:'Collection progress'})).not.toBeInTheDocument()
})
it('does not read status without run viewing permission and avoids evidence reads without its permission',async()=>{
 await render({...session,context:{...session.context!,permissions:[]}});expect(transport.get).not.toHaveBeenCalled()
 state='Succeeded';await act(async()=>root!.render(tree({...session,context:{...session.context!,permissions:session.context!.permissions.filter(x=>x!==P.artimationEvidenceView)}})))
 await expect.element(page.getByText(/Evidence status requires evidence viewing permission/)).toBeVisible()
 expect(transport.get.mock.calls.some(([url])=>String(url).includes('/evidence/'))).toBe(false)
})
it('keeps compact live progress responsive at all five widths',async()=>{
 await render();await expect.element(page.getByText('Conditional Access Policy')).toBeVisible()
 for(const width of [1366,1920,2560,1024,390]){await act(async()=>page.viewport(width,900));expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width+1)}
})
it('Artifact collection can opt into watching after review and confirmation without specifying a Connection',async()=>{
 await render(session,'artifact');await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByRole('heading',{name:'Conditional Access Policy'})).toBeVisible();expect(transport.post).not.toHaveBeenCalled()
 await act(async()=>userEvent.click(page.getByRole('checkbox',{name:'Watch collection after starting'})))
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})))
 await expect.element(page.getByRole('region',{name:'Collection progress'})).toBeVisible();await expect.element(page.getByText('1 recorded steps settled · 1 running')).toBeVisible()
 expect(Object.keys(transport.post.mock.calls[0][1]).sort()).toEqual(['assessmentId','idempotencyKey']);expect(transport.post.mock.calls[0][1].assessmentId).toBeNull()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Hide progress'})));await expect.element(page.getByRole('region',{name:'Collection progress'})).not.toBeInTheDocument()
})
it('automatically targets one matching Assessment and requires a choice when several match',async()=>{
 artifactAssessments=[{assessmentId:assessment,name:'Primary Assessment',status:'InProgress',available:true,unavailableReason:null}]
 await render(session,'artifact');await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByText(/recorded for/)).toBeVisible();await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})))
 expect(transport.post.mock.calls[0][1].assessmentId).toBe(assessment)
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Close',exact:true})));await expect.element(page.getByRole('dialog',{name:'Collect Artifact'})).not.toBeInTheDocument()
 artifactAssessments=[{assessmentId:assessment,name:'Primary Assessment',status:'InProgress',available:true,unavailableReason:null},{assessmentId:'assessment-two',name:'Second Assessment',status:'Draft',available:true,unavailableReason:null}]
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByRole('combobox',{name:'Collect for Assessment'})).toBeVisible();await expect.element(page.getByRole('button',{name:'Confirm collection'})).toBeDisabled()
 await act(async()=>userEvent.click(page.getByRole('combobox',{name:'Collect for Assessment'})));await act(async()=>userEvent.click(page.getByRole('option',{name:/Second Assessment/})));await expect.element(page.getByRole('listbox')).not.toBeInTheDocument()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})));expect(transport.post.mock.calls[1][1].assessmentId).toBe('assessment-two')
})
it('bulk Assessment collection watches one admitted Artifact at a time while preserving its exact scope',async()=>{
 watchedAssessment=assessment;await render(session,'assessment');await act(async()=>userEvent.click(page.getByRole('button',{name:'Collect Now',exact:true})))
 await expect.element(page.getByRole('checkbox',{name:'Conditional Access Policy'})).toBeVisible()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Select all available Artifacts'})))
 await act(async()=>userEvent.click(page.getByRole('checkbox',{name:'Watch collection after starting'})))
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})))
 await expect.element(page.getByRole('region',{name:'Collection progress'})).toBeVisible();await expect.element(page.getByRole('region',{name:'Collection progress'}).getByText('Conditional Access Policy')).toBeVisible()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Watch Second configured Artifact'})))
 await expect.element(page.getByRole('region',{name:'Collection progress'}).getByText('Second configured Artifact')).toBeVisible()
 expect(transport.post.mock.calls[0][1].artifactIds).toEqual([artifact,second]);expect(Object.keys(transport.post.mock.calls[0][1]).sort()).toEqual(['artifactIds','idempotencyKey'])
})
it('shows a server-confirmed Microsoft sign-in checkpoint without exposing identity or pretending progress',async()=>{
 const fallback=transport.get.getMockImplementation()!
 transport.get.mockImplementation(async(url:string,...args:unknown[])=>{
  const response=await fallback(url,...args)
  if(url.endsWith('/operational-state'))response.data.nodes={skip:0,take:100,totalCount:1,items:[{id:'node',nodeId:'authenticate',nodeType:'Action',state:'Running',executionCount:1,retryCount:0,iterationCount:0,lastAttemptId:'attempt',failureCode:null,updatedAtUtc:new Date().toISOString(),microsoftAuthenticationActive:true}]}
  return response
 })
 await render();await expect.element(page.getByText(/Microsoft sign-in checkpoint is active/)).toBeVisible()
 expect(document.body.textContent).not.toContain('directoryTenantId');expect(document.body.textContent).not.toMatch(/\d+%/)
 await expect.element(page.getByRole('progressbar',{name:'Collection is active'})).toBeVisible()
})
it('continues observing completed uploads until quarantine settlement is confirmed',async()=>{
 state='Succeeded';evidenceState='Uploading';let quarantined=false;const fallback=transport.get.getMockImplementation()!
 transport.get.mockImplementation(async(url:string,...args:unknown[])=>{
  const response=await fallback(url,...args);if(quarantined)evidenceState='Quarantined';if(url.includes('/evidence/jobs/'))response.data.state=evidenceState;if(url.endsWith('/operational-state'))response.data.summary.evidenceState=evidenceState;return response
 })
 await render();await expect.element(page.getByText(/1 of 1 evidence outputs materialized · Uploading/)).toBeVisible()
 expect(document.body.textContent).toContain('Status updates automatically');quarantined=true;const before=transport.get.mock.calls.length
 await act(async()=>vi.waitFor(()=>expect(transport.get.mock.calls.length).toBeGreaterThan(before),{timeout:8000}))
 await expect.element(page.getByText(/1 of 1 evidence outputs materialized · Quarantined/)).toBeVisible()
})
it('starts a distinct collection only after a new review while preserving uncertain request retries',async()=>{
 await render(session,'artifact');await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByRole('button',{name:'Confirm collection'})).toBeEnabled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})))
 await expect.element(page.getByText(/Initial admission state: Queued/)).toBeVisible();const first=transport.post.mock.calls[0][1].idempotencyKey
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Close',exact:true})))
 await expect.element(page.getByRole('dialog',{name:'Collect Artifact'})).not.toBeInTheDocument()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByRole('button',{name:'Confirm collection'})).toBeEnabled();expect(transport.post).toHaveBeenCalledTimes(1)
 transport.post.mockRejectedValueOnce(new Error('Lost response'))
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})))
 await expect.element(page.getByRole('button',{name:'Retry original collection'})).toBeEnabled();const uncertain=transport.post.mock.calls[1][1].idempotencyKey;expect(uncertain).not.toBe(first)
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Close',exact:true})))
 await expect.element(page.getByRole('dialog',{name:'Collect Artifact'})).not.toBeInTheDocument()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Run Now',exact:true})))
 await expect.element(page.getByRole('button',{name:'Retry original collection'})).toBeEnabled()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Retry original collection'})))
 await expect.element(page.getByText(/Initial admission state: Queued/)).toBeVisible();expect(transport.post.mock.calls[2][1].idempotencyKey).toBe(uncertain)
})

it('automatically follows the next Assessment Artifact after the watched collection settles',async()=>{
 watchedAssessment=assessment;await render(session,'assessment');await act(async()=>userEvent.click(page.getByRole('button',{name:'Collect Now',exact:true})))
 await expect.element(page.getByRole('checkbox',{name:'Conditional Access Policy'})).toBeVisible()
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Select all available Artifacts'})))
 await act(async()=>userEvent.click(page.getByRole('checkbox',{name:'Watch collection after starting'})))
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Confirm collection'})))
 await expect.element(page.getByRole('region',{name:'Collection progress'}).getByText('Conditional Access Policy')).toBeVisible()
 const fallback=transport.get.getMockImplementation()!
 transport.get.mockImplementation(async(url:string,...args:unknown[])=>{
  const response=await fallback(url,...args)
  if(url.includes('/job-artifact')&&!url.includes('/evidence/')){
   response.data.state='Succeeded'
   if(response.data.summary)response.data.summary.evidenceState='Released'
  }
  return response
 })
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Refresh collection progress'})))
 await expect.element(page.getByRole('region',{name:'Collection progress'}).getByText('Second configured Artifact')).toBeVisible()
 expect(transport.post).toHaveBeenCalledTimes(1)
})