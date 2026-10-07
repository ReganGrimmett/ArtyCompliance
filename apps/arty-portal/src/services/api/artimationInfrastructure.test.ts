import { beforeEach, expect, it, vi } from 'vitest'
const transport=vi.hoisted(()=>({get:vi.fn(),post:vi.fn()}))
vi.mock('./client',()=>({apiClient:transport}))
import { planInfrastructure,deployInfrastructure,latestInfrastructure,readInfrastructureIdentityInventory,testInfrastructure,planRunnerRelease,updateRunnerRelease } from './artimationInfrastructure'
const intent={browser:true,powerShell:false,evidenceStorage:true};const signal=new AbortController().signal
const receipt={targetOrganizationId:'target',deploymentId:'id',state:'Initializing',failureCode:null,updatedAtUtc:'2026-10-05T12:00:00Z'}
beforeEach(()=>vi.resetAllMocks())
it('sends only selected capabilities to the exact Target plan',async()=>{
 transport.post.mockResolvedValue({data:{targetOrganizationId:'target',profile:'Development host',canDeploy:false,requirements:[{name:'Host',state:'BLOCKED',detail:'Not enabled'}]}})
 await planInfrastructure('target',intent,signal)
 expect(transport.post).toHaveBeenCalledWith('/api/organizations/target/artimation/infrastructure/plan',intent,{signal})
})
it('rejects foreign and malformed readiness instead of offering deployment',async()=>{
 transport.post.mockResolvedValueOnce({data:{targetOrganizationId:'foreign',profile:'Host',canDeploy:true,requirements:[]}})
 await expect(planInfrastructure('target',intent,signal)).rejects.toThrow('scope')
 transport.post.mockResolvedValueOnce({data:{targetOrganizationId:'target',profile:'Host',canDeploy:true,requirements:[{name:'Host',state:'INVENTED',detail:'x'}]}})
 await expect(planInfrastructure('target',intent,signal)).rejects.toThrow('scope')
})
it('reads exact Target identity roles and rejects foreign or malformed classifications',async()=>{
 const inventory={targetOrganizationId:'target',hasCollision:false,summary:'Separate identities.',items:[{kind:'CollectorConnection' as const,name:'Arty Compliance Collector',directoryTenantId:'tenant',applicationId:null,servicePrincipalObjectId:'principal',status:'Approved'}]}
 transport.get.mockResolvedValueOnce({data:inventory});expect(await readInfrastructureIdentityInventory('target',signal)).toEqual(inventory)
 expect(transport.get).toHaveBeenLastCalledWith('/api/organizations/target/artimation/infrastructure/identity-inventory',{signal})
 transport.get.mockResolvedValueOnce({data:{...inventory,targetOrganizationId:'foreign'}});await expect(readInfrastructureIdentityInventory('target',signal)).rejects.toThrow('scope')
 transport.get.mockResolvedValueOnce({data:{...inventory,items:[{...inventory.items[0],kind:'Invented'}]}});await expect(readInfrastructureIdentityInventory('target',signal)).rejects.toThrow('scope')
})
it('retains a bounded deployment timeout and request cancellation',async()=>{
 transport.post.mockResolvedValue({data:receipt});expect((await deployInfrastructure('target',intent,signal)).state).toBe('Initializing')
 expect(transport.post).toHaveBeenCalledWith('/api/organizations/target/artimation/infrastructure/deployments',intent,{signal,timeout:300000})
})
it('accepts no persisted receipt and rejects foreign status',async()=>{
 transport.get.mockResolvedValueOnce({status:204});expect(await latestInfrastructure('target',signal)).toBeNull()
 transport.get.mockResolvedValueOnce({data:{...receipt,targetOrganizationId:'foreign'}});await expect(latestInfrastructure('target',signal)).rejects.toThrow('scope')
})
it('requires the same deployment identity for configuration-test receipts',async()=>{
 transport.post.mockResolvedValueOnce({data:{...receipt,deploymentId:'other'}});await expect(testInfrastructure('target','id',signal)).rejects.toThrow('receipt')
 transport.post.mockResolvedValueOnce({data:{...receipt,state:'Active'}});expect((await testInfrastructure('target','id',signal)).state).toBe('Active')
})
it('does not accept a success invented outside the persisted lifecycle',async()=>{
 transport.post.mockResolvedValue({data:{...receipt,state:'Ready'}});await expect(deployInfrastructure('target',intent,signal)).rejects.toThrow('scope')
})
const release={targetOrganizationId:'target',deploymentId:'id',runnerType:'Web' as const,runnerCount:2,currentVersion:'1.0',releaseVersion:'2.0',canUpdate:true,reviewFingerprint:'a'.repeat(64),requirements:[]}
it('sends only reviewed server release receipt and exact deployment to update',async()=>{
 transport.post.mockResolvedValueOnce({data:release});expect(await planRunnerRelease('target','id','Web',signal)).toEqual(release)
 transport.post.mockResolvedValueOnce({data:{...receipt,state:'Active',requiresConfigurationVerification:true}})
 expect((await updateRunnerRelease('target',release,signal)).requiresConfigurationVerification).toBe(true)
 expect(transport.post).toHaveBeenLastCalledWith('/api/organizations/target/artimation/infrastructure/deployments/id/runner-release',{runnerType:'Web',reviewFingerprint:'a'.repeat(64)},{signal,timeout:60000})
})
it('denies foreign deployment, changed runner and invented release fingerprint',async()=>{
 for(const changed of [{targetOrganizationId:'foreign'},{deploymentId:'other'},{runnerType:'Windows'},{runnerCount:0},{runnerCount:11},{reviewFingerprint:'invented'}]){
  transport.post.mockResolvedValueOnce({data:{...release,...changed}});await expect(planRunnerRelease('target','id','Web',signal)).rejects.toThrow('scope')
 }
 transport.post.mockClear();await expect(updateRunnerRelease('target',{...release,canUpdate:false},signal)).rejects.toThrow('unavailable');expect(transport.post).not.toHaveBeenCalled()
})
