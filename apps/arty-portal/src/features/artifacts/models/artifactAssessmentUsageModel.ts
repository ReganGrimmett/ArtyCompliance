export interface ArtifactAssessmentUsage {

assessmentId:string

artifactId:string

assessmentName:string

framework:string

controlId:string

objectiveId:string

status:string

}


export const artifactAssessmentUsagePreview:

ArtifactAssessmentUsage[] = [

{
assessmentId:"assessment-001",
artifactId:"artifact-001",
assessmentName:"Regan Security Assessment",
framework:"CMMC Level 2",
controlId:"AC.L2-3.1.1",
objectiveId:"AC.L2-3.1.1[a]",
status:"Evidence Required",
},

{
assessmentId:"assessment-002",
artifactId:"artifact-002",
assessmentName:"Annual Compliance Review",
framework:"NIST 800-171",
controlId:"3.1.2",
objectiveId:"3.1.2[a]",
status:"Accepted",
},

]

