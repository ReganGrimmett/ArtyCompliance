export default function WorkspaceTabs(
props:{
tabs:string[]
}
){

return (

<nav>

{
props.tabs.map(
tab =>
<button key={tab}>
{tab}
</button>
)
}

</nav>

)

}
