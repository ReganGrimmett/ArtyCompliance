export interface FrameworkVersionMigration {

frameworkId:string

fromVersion:number

toVersion:number

migratedRelationships:number

}


export function hasMigrationChanges(
migration:FrameworkVersionMigration
){

return (
migration.toVersion >
migration.fromVersion
)

}
