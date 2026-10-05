import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtifactCollectionConnectionPanel from '../../src/features/artimation/ArtifactCollectionConnectionPanel'
import { assertArtimationAccessibility } from './accessibility'
const transport=vi.hoisted(()=>({get:vi.fn(),put:vi.fn()}));vi.mock('../../src/services/api/client',()=>({apiClient:transport}))
const target='target';const artifact='artifact';let saved={targetOrganizationId:target,artifactId:artifact,concurrencyToken:'token-one',connectionId:null as string|null,connectionName:null as string|null}
const session:ArtySessionValue={context:{organizationId:target,organizationName:'Target',targetOrganizationId:target,targetOrganizationName:'Target',actorOrganizationId:target,actorOrganizationName:'Target',role:'Owner',accessPath:'DirectMember',accessGrantId:null,designation:null,token:'test-only',permissions:[P.artimationConnectionView]},account:null,workspaces:[],workspaceSessionKey:'defaults',preferredWorkspaceKey:null,initializing:false,busy:false,error:null,signIn:async()=>{},selectWorkspace:async()=>{},chooseWorkspace:()=>{},signOut:async()=>{},clearError:()=>{}}
let root:Root|null=null;let host:HTMLDivElement|null=null;const notified=vi.fn()
async function render(editable=true){Object.assign(globalThis,{IS_REACT_ACT_ENVIRONMENT:true});host=document.createElement('div');document.body.append(host);root=createRoot(host);await act(async()=>root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline/><ArtySessionContext.Provider value={session}><ArtifactCollectionConnectionPanel artifactId={artifact} editable={editable} onSaved={notified}/></ArtySessionContext.Provider></ThemeProvider>))}
beforeEach(()=>{vi.clearAllMocks();saved={targetOrganizationId:target,artifactId:artifact,concurrencyToken:'token-one',connectionId:null,connectionName:null};transport.get.mockImplementation(async(url:string)=>({data:url.endsWith('collection-connection')?saved:{items:[{id:'connection',key:'Approved browser collection',targetOrganizationId:target,serviceType:'browser'}],totalCount:1,skip:0,take:25}}));transport.put.mockImplementation(async()=>{saved={...saved,concurrencyToken:'token-two',connectionId:'connection',connectionName:'Approved browser collection'};return{data:saved}})})
afterEach(async()=>{try{await assertArtimationAccessibility(document.body)}finally{await act(async()=>root?.unmount());host?.remove();root=null;host=null;vi.resetAllMocks()}})
it('saves a named governed default with exact concurrency and without runtime or credentials',async()=>{
 await render();await expect.element(page.getByRole('combobox',{name:'Default collection Connection'})).toBeVisible()
 await act(async()=>userEvent.click(page.getByRole('combobox',{name:'Default collection Connection'})));await act(async()=>userEvent.click(page.getByRole('option',{name:'Approved browser collection · browser'})))
 await expect.element(page.getByRole('listbox')).not.toBeInTheDocument()
 await expect.poll(()=>document.querySelectorAll('.MuiPopover-root').length).toBe(0)
 await act(async()=>userEvent.click(page.getByRole('button',{name:'Save collection Connection'})));await expect.poll(()=>notified.mock.calls.length).toBe(1)
 expect(transport.put.mock.calls[0][1]).toEqual({expectedConcurrencyToken:'token-one',connectionId:'connection'})
 await expect.element(page.getByText('Saved Connection: Approved browser collection')).toBeVisible()
})
it('read-only authoring hides mutation controls',async()=>{
 await render(false);await expect.element(page.getByRole('button',{name:'Save collection Connection'})).not.toBeInTheDocument();expect(transport.put).not.toHaveBeenCalled()
})