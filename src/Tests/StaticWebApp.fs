module StaticWebApp

open Expecto
open Farmer
open Farmer.Builders
open Farmer.WebApp
open Farmer.Arm
open System

let tests =
    testList "Static Web App Tests" [
        test "Creates a basic static web app" {
            let swa = staticWebApp {
                name "foo"
                api_location "api"
                app_location "app"
                artifact_location "artifact"
                branch "feature"
                repository "https://compositional-it.com"
            }

            let swaArm =
                (swa :> IBuilder).BuildResources(Location.WestEurope).[0] :?> StaticSite

            Expect.equal swaArm.ApiLocation (Some "api") "Api"
            Expect.equal swaArm.Name (ResourceName "foo") "Name"
            Expect.equal swaArm.AppLocation "app" "AppLocation"
            Expect.equal swaArm.AppArtifactLocation (Some "artifact") "ArtifactLocation"
            Expect.equal swaArm.Branch "feature" "Branch"
            Expect.equal swaArm.Repository (Uri "https://compositional-it.com") "Repository"
        }
        test "Defaults to master branch" {
            let swa = staticWebApp {
                name "foo"
                repository "https://compositional-it.com"
            }

            let swaArm =
                (swa :> IBuilder).BuildResources(Location.WestEurope).[0] :?> StaticSite

            Expect.equal swaArm.Branch "master" "Branch"
        }
        test "Defaults to the Free sku" {
            let swa = staticWebApp {
                name "foo"
                repository "https://compositional-it.com"
            }

            let swaArm =
                (swa :> IBuilder).BuildResources(Location.WestEurope).[0] :?> StaticSite

            Expect.equal swaArm.Sku Farmer.StaticWebApp.Sku.Free "Sku should default to Free"

            let template = arm { add_resource swa }
            let jsn = template.Template |> Writer.toJson
            let jobj = jsn |> Newtonsoft.Json.Linq.JObject.Parse
            let sku = jobj.SelectToken("resources[?(@.name=='foo')].sku")
            Expect.equal (sku.SelectToken(".Name").ToString()) "Free" "sku name"
            Expect.equal (sku.SelectToken(".Tier").ToString()) "Free" "sku tier"
        }
        test "Supports setting the sku and tier" {
            let swa = staticWebApp {
                name "foo"
                repository "https://dev.azure.com/myorg/_git/myrepo"
                provider "DevOps"
                sku Farmer.StaticWebApp.Sku.Standard
            }

            let swaArm =
                (swa :> IBuilder).BuildResources(Location.WestEurope).[0] :?> StaticSite

            Expect.equal swaArm.Sku Farmer.StaticWebApp.Sku.Standard "Sku not set"

            let template = arm { add_resource swa }
            let jsn = template.Template |> Writer.toJson
            let jobj = jsn |> Newtonsoft.Json.Linq.JObject.Parse
            let sku = jobj.SelectToken("resources[?(@.name=='foo')].sku")
            Expect.equal (sku.SelectToken(".Name").ToString()) "Standard" "sku name"
            Expect.equal (sku.SelectToken(".Tier").ToString()) "Standard" "sku tier"
        }
        test "Supports app settings" {
            let swa = staticWebApp {
                name "foo"
                repository "https://compositional-it.com"
                app_settings [ "foo", "bar"; "blip", "blop" ]

            }

            let swaArm =
                (swa :> IBuilder).BuildResources(Location.WestEurope).[1] :?> StaticSites.Config

            Expect.equal swaArm.Properties (Map [ "foo", "bar"; "blip", "blop" ]) "App Settings not set"
        }
        test "Supports Azure DevOps as the source control provider" {
            let swa = staticWebApp {
                name "foo"
                repository "https://dev.azure.com/myorg/_git/myrepo"
                provider "DevOps"
            }

            let swaArm =
                (swa :> IBuilder).BuildResources(Location.WestEurope).[0] :?> StaticSite

            Expect.equal swaArm.Provider (Some "DevOps") "Provider not set"

            let template = arm { add_resource swa }
            let jsn = template.Template |> Writer.toJson
            let jobj = jsn |> Newtonsoft.Json.Linq.JObject.Parse
            let props = jobj.SelectToken("resources[?(@.name=='foo')].properties")
            let provider = props.SelectToken(".provider").ToString()
            Expect.equal provider "DevOps" "provider property missing from ARM output"
        }
        test "Does not emit a provider when not set" {
            let swa = staticWebApp {
                name "foo"
                repository "https://compositional-it.com"
            }

            let swaArm =
                (swa :> IBuilder).BuildResources(Location.WestEurope).[0] :?> StaticSite

            Expect.equal swaArm.Provider None "Provider should default to None"

            let template = arm { add_resource swa }
            let jsn = template.Template |> Writer.toJson
            let jobj = jsn |> Newtonsoft.Json.Linq.JObject.Parse
            let props = jobj.SelectToken("resources[?(@.name=='foo')].properties")
            let providerToken = props.SelectToken("provider")
            Expect.isTrue (isNull providerToken) "provider should not be emitted when unset"
        }
    ]