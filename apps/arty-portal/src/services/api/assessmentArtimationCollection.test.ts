import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { collectConfiguredArtifact, readArtifactCollection } from './assessmentArtimationCollection'
afterEach(()=>vi.restoreAllMocks())
const signal=new AbortController().signal
const receipt=(assessmentId:string|null)=>({admissionId:'admission',job:{targetOrganizationId:'target',assessmentId,id:'job',executionId:'execution'}})
it('accepts only organization Artifact collection receipts while sending only the durable key',async()=>{
 const post=vi.spyOn(apiClient,'post').mockResolvedValue({data:receipt(null)})
 await expect(collectConfiguredArtifact('target','artifact','original',signal)).resolves.toEqual(receipt(null))
 expect(post.mock.calls[0][1]).toEqual({idempotencyKey:'original'})
})
it('never accepts an Assessment-scoped receipt for organization Artifact collection',async()=>{
 vi.spyOn(apiClient,'post').mockResolvedValue({data:receipt('different')})
 await expect(collectConfiguredArtifact('target','artifact','original',signal)).rejects.toThrow('Unexpected Artifact collection receipt')
})
it('checks the target and originating Artifact on collection readiness',async()=>{
 vi.spyOn(apiClient,'get').mockResolvedValue({data:{targetOrganizationId:'foreign',item:{artifactId:'artifact',name:'Saved Artifact',available:true}}})
 await expect(readArtifactCollection('target','artifact',signal)).rejects.toThrow('Unexpected Artifact collection scope')
})