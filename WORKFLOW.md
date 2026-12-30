# RestaurantHub workflow

## First run on this development machine

The local development database already has the assignment migration. For a fresh configured SQL Server database run the following from the solution directory.

    dotnet ef database update --project RestaurantHub.Infrastructure --startup-project RestaurantHub.API --configuration Release

Create the first platform administrator in an interactive terminal.

    dotnet run --project RestaurantHub.API -c Release -- --create-admin

Enter an unused email and a password with at least eight characters including uppercase, lowercase, a digit and a symbol. Input is hidden. The command exits after setup. Existing customer accounts cannot be promoted through this command. Public registration creates customers only.

Start one API instance with either the http or https profile in Visual Studio, or run this command. Both profiles listen on http://localhost:5071, which Vite uses for local /api requests.

    dotnet run --project RestaurantHub.API --launch-profile http

In another terminal start the client.

    cd RestaurantHub.Client
    npm ci
    npm run dev

Open http://localhost:5173. Use separate browser profiles for simultaneous account testing.

## Service flow

1. Sign in as the platform admin. Enter the restaurant and its new manager's details together. Each account needs a unique email. Share credentials privately.
2. As manager, open Manage restaurants and select the assigned location. Open Kitchen team and create a chef. Add dishes with prices and optional photos. Uploaded JPEG, PNG or WebP files up to 8 MB are resized to a maximum side of 800 pixels and stored as JPEG data in the menu record. An upload takes priority over a URL. Check GST settings if applicable.
3. Open Menu QR code and download the SVG. It links to /restaurants/{id}. For printing, set VITE_PUBLIC_URL in RestaurantHub.Client/.env.local to the reachable frontend origin, restart Vite or rebuild, and download again. The production host must serve the React entry page for deep links and proxy /api to the API. Test the link from a phone before printing.
4. For local phone testing on a trusted Wi-Fi network, run npm run dev -- --host 0.0.0.0 and open the frontend using the computer's LAN address instead of localhost. If VITE_PUBLIC_URL is unset the code uses the current origin. Use test credentials on HTTP. Use HTTPS for real service.
5. Customers browse anonymously and sign in or register to submit a cart. Managers accept or reject pending orders. After accepting, choose the assigned chef on the order. Reassignment is available until cooking starts.
6. The assigned chef selects Start preparing and then Mark ready. Managers complete ready orders. Customers can download completed invoices. Order lists refresh every 15 seconds or on Refresh.
7. For an older order already in Preparing with no chef, the manager can assign one once. Finish preparation or reassign accepted work before removing a chef.
