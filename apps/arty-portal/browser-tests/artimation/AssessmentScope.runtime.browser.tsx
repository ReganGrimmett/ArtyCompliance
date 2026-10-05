import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach,beforeEach,expect,it,vi } from 'vitest'
import { page,userEvent } from 'vitest/browser'
import { CssBaseline,ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext,type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import AssessmentArtifactScopePanel from '../../src/features/assessments/AssessmentArtifactScopePanel'
import { assertArtimationAccessibility } from './accessibility'
const transport=vi.hoisted(()=>({get:vi.fn(),put:vi.fn()}));vi.mock('../../src/services/api/client',()=>({apiClient:transport}))
const target='10000000-0000-0000-0000-000000000001',assessment='20000000-0000-0000-0000-000000000001'
const definitions=['Client device types','Client technologies','Client service agreements'].map((name,i)=>({id:'category-'+i,name,targetOrganizationId:target,selectionMode:'Single',values:['First choice','Second choice'].map((name,j)=>({id:`value-${i}-${j}`,name,targetOrganizationId:target,definitionId:'category-'+i,isActive:true,isArchived:false}))}))
const scope={targetOrganizationId:target,assessmentId:assessment,concurrencyToken:'server-token',definitions,selections:[]}
const session:ArtySessionValue={context:{organizationId:target,organizationName:'Target',targetOrganizationId:target,targetOrganizationName:'Target',actorOrganizationId:target,actorOrganizationName:'Target',role:'Owner',accessPath:'DirectMember',accessGrantId:null,designation:null,token:'test-only',permissions:[P.assessmentView,P.applicabilityView,P.applicabilityScopeManage,P.artifactView]},account:null,workspaces:[],workspaceSessionKey:'scope',preferredWorkspaceKey:null,initializing:false,busy:false,error:null,signIn:async()=>{},selectWorkspace:async()=>{},chooseWorkspace:()=>{},signOut:async()=>{},clearError:()=>{}}
let root:Root|null=null,host:HTMLDivElement|null=null;const changed=vi.fn(async()=>{})
function tree(current=session,finalized=false){return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline/><ArtySessionContext.Provider value={current}><MemoryRouter><AssessmentArtifactScopePanel organizationId={target} assessmentId={assessment} assessmentConcurrencyToken="old-prop-token" isFinalized={finalized} onChanged={changed}/></MemoryRouter></ArtySessionContext.Provider></ThemeProvider>}
async function render(current=session,finalized=false){Object.assign(globalThis,{IS_REACT_ACT_ENVIRONMENT:true});host=document.createElement('div');document.body.append(host);root=createRoot(host);await act(async()=>root!.render(tree(current,finalized)))}
beforeEach(()=>{vi.clearAllMocks();transport.get.mockResolvedValue({data:scope});transport.put.mockResolvedValue({data:{assessmentId:assessment,concurrencyToken:'new-token'}})})
afterEach(async()=>{try{await assertArtimationAccessibility(document.body)}finally{await act(async()=>root?.unmount());host?.remove();root=null;host=null;vi.resetAllMocks();await page.viewport(1440,900)}})
it('uses exact Artifact Settings categories and supports multiple values even for a single-value Artifact category',async()=>{
 await render();const input=page.getByRole('combobox',{name:'Client device types',exact:true});await expect.element(input).toBeVisible()
 await act(async()=>userEvent.click(input));await act(async()=>userEvent.click(page.getByRole('option',{name:'First choice',exact:true})));await act(async()=>userEvent.click(page.getByRole('option',{name:'Second choice',exact:true})));await act(async()=>userEvent.keyboard('{Escape}'))
 expect(transport.put).not.toHaveBeenCalled();await act(async()=>userEvent.click(page.getByRole('button',{name:'Save Assessment Scope',exact:true})))
 await expect.poll(()=>changed.mock.calls.length).toBe(1);expect(transport.put.mock.calls[0][1]).toEqual({expectedConcurrencyToken:'server-token',selections:[{definitionId:'category-0',valueIds:['value-0-0','value-0-1']},{definitionId:'category-1',valueIds:[]},{definitionId:'category-2',valueIds:[]}]})
 expect(document.querySelector('a[href="/artifacts?view=settings&settingsTab=applicability"]')).not.toBeNull()
})
it('makes finalized or unauthorized scope read only and fits required responsive widths',async()=>{
 await render(session,true);await expect.element(page.getByRole('combobox',{name:'Client device types',exact:true})).toBeDisabled();await expect.element(page.getByText('Finalized Assessment scope is read only.')).toBeVisible()
 for(const width of [1366,1920,2560,1024,390]){await act(async()=>{await page.viewport(width,900);await new Promise<void>(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done())))});expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width+1)}
 await act(async()=>root!.render(tree({...session,context:{...session.context!,permissions:[P.assessmentView,P.applicabilityView]}})));await expect.element(page.getByRole('combobox',{name:'Client technologies',exact:true})).toBeDisabled()
})
it('aborts stale responses and does not expose another Target catalog',async()=>{
 let settle!:(value:unknown)=>void;transport.get.mockImplementation(()=>new Promise(done=>{settle=done}));await render();const signal=transport.get.mock.calls[0][1].signal
 await act(async()=>root!.render(tree({...session,workspaceSessionKey:'foreign',context:{...session.context!,targetOrganizationId:'foreign'}})));await act(async()=>settle({data:scope}));expect(signal.aborted).toBe(true);expect(document.body.textContent).not.toContain('Client device types')
 transport.get.mockResolvedValue({data:{...scope,targetOrganizationId:'foreign'}});await act(async()=>root!.render(tree()));await expect.element(page.getByRole('alert')).toBeVisible();expect(document.body.textContent).not.toContain('Client device types')
})
it('explains empty and inactive historical scope without inventing current matches',async()=>{
 transport.get.mockResolvedValue({data:{...scope,definitions:[],selections:[{definitionId:'old',valueId:'retired',definitionName:'Old',valueName:'Retired',available:false}]}});await render()
 await expect.element(page.getByText('No active applicability categories are configured. Configure them in Artifact Settings before selecting Assessment scope.')).toBeVisible()
 await expect.element(page.getByText('Some historical scope values are no longer active. They remain in scope history but cannot establish current applicability. Review and save the active scope.')).toBeVisible()
})