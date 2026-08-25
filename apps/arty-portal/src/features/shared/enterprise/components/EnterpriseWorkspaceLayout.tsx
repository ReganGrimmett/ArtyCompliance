export interface EnterpriseWorkspaceLayoutProps {

title:string

description?:string

children:React.ReactNode

}


export default function EnterpriseWorkspaceLayout(
props:EnterpriseWorkspaceLayoutProps
){

return (

<section>

<header>

<h1>
{props.title}
</h1>

{props.description &&
<p>
{props.description}
</p>
}

</header>


{props.children}

</section>

)

}
