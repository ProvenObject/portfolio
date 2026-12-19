# Deploying over FTP

This guide is for putting the site on **tokelomashiane.com** with [Absolute Hosting](https://www.absolutehosting.co.za/)'s .NET hosting, where the Lawforce site already runs. Their .NET plans run on Windows servers with IIS, managed through a control panel (usually SolidCP, sometimes Plesk), so the menu names below may differ slightly from what you see. The steps work for any Windows .NET host.

## Before the first upload

1. **Check that the server runs .NET 10.** This site targets .NET 10. Look in the control panel or the help pages for "ASP.NET Core 10" or ".NET 10". If you can't find it, ask support (questions below). If they only offer an older version, use [Plan B](#plan-b-the-host-doesnt-have-net-10).
2. **Add tokelomashiane.com to your hosting** if it isn't there yet: the control panel lists the websites in your package. If the Lawforce site is in the same account, take care to upload into tokelomashiane.com's folder, not Lawforce's.
3. **Get your FTP details** from the control panel: server address, username, password and port. If FTPS ("FTP over TLS") is offered, use it: plain FTP sends your password unencrypted.
4. **Find the site's root folder.** It's often called `wwwroot` (SolidCP), `httpdocs` (Plesk) or `site\wwwroot`. Whatever is in this folder is what the server runs.
5. **Install an FTP client.** This guide uses [FileZilla Client](https://filezilla-project.org/) (decline any bundled offers in the installer). [WinSCP](https://winscp.net/) works just as well.

Keep your FTP password in a password manager, and never put it in the repository: the repository is public.

Questions worth sending Absolute Hosting's support if the panel doesn't answer them:

- Does my plan support ASP.NET Core 10 (the .NET 10 Hosting Bundle)?
- Is my site's application pool 32-bit or 64-bit? (Only matters for Plan B.)
- Do you support FTPS, and is there a free Let's Encrypt certificate?
- Is tokelomashiane.com's DNS pointing at my hosting?

## 1. Build the site

From the repository folder, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\publish.ps1
```

The script runs the tests, deletes the old `publish` folder and builds a fresh Release copy into `publish/`. It ends by printing the number of files and their size (about 1 MB).

The `-ExecutionPolicy Bypass` part is there because Windows blocks scripts by default. If you've allowed local scripts on your PC (`Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`), plain `.\publish.ps1` works too.

What ends up in `publish/`:

| File or folder | What it is |
| --- | --- |
| `Portfolio.Web.dll` | Your compiled C# code. |
| `web.config` | Tells IIS to run the app through the ASP.NET Core Module. Made by `dotnet publish`. |
| `Data/` | `profile.json` and `projects.json`. |
| `wwwroot/` | CSS, JavaScript, images and the CV PDF, plus ready-made compressed copies (`.br` and `.gz`). |
| `Portfolio.Web.staticwebassets.endpoints.json` | A list of every file in `wwwroot` with its fingerprint, made during publish. |
| `*.deps.json`, `*.runtimeconfig.json` | Tell .NET which version and libraries to load. |
| `*.pdb` | Debug symbols. They make error messages more useful. |
| `appsettings*.json` | Settings, such as how much to log. |
| `Portfolio.Web.exe` | A launcher for running the app outside IIS. IIS doesn't use it, but it's harmless. |

## 2. Upload it the first time

1. In FileZilla, open **File → Site Manager → New site** and enter your details. Set **Encryption** to "Require explicit FTP over TLS" if your host supports it, and **Logon Type** to "Normal".
2. Connect. Your computer is on the left and the server is on the right.
3. On the right, open the site's root folder. Delete the host's placeholder files, such as `index.html`, `default.aspx` or `hostingstart.html`, so they can't get in your app's way.
4. On the left, open your `publish` folder. Select **everything inside it** (not the `publish` folder itself) and drag it to the right.
5. Visit your domain. The first visit takes a few seconds while the app starts.

The server should end up looking like this:

```text
httpdocs/                     The site root (yours may have another name)
├── web.config
├── Portfolio.Web.dll
├── Portfolio.Web.staticwebassets.endpoints.json
├── ...                       The other files from publish/
├── Data/
│   ├── profile.json
│   └── projects.json
└── wwwroot/
    ├── css/
    ├── files/                The CV PDF
    ├── img/
    └── js/
```

> **Watch out:** on some hosts the site root is itself called `wwwroot`. Your app's own `wwwroot` folder still goes *inside* it, so the stylesheet ends up at `wwwroot/wwwroot/css/site.css` on the server. That's correct.

## 3. Upload a new version

While the site is running, the server keeps the `.dll` files locked, so uploads fail or leave a half-updated site. `app_offline.htm` solves that: while a file with that name sits in the site root, IIS stops the app and shows the file to visitors instead.

1. Run the publish script again.
2. Upload `deploy/app_offline.htm` to the site root. The app stops, and visitors see a "back in a minute" page that refreshes itself.
3. Upload everything inside `publish/` again. When FileZilla asks about files that already exist, choose **Overwrite** and tick **Always use this action**.
4. Delete `app_offline.htm` from the server. The app starts again on the next visit.
5. Check the site (see [step 5](#5-check-that-everything-works)).

**Always upload the whole `publish` folder**, even after a one-line CSS change. The server sends browsers the compressed copies (`site.css.br`, `site.css.gz`) and checks files against the fingerprint list, and publish makes all of those together. A `site.css` uploaded on its own falls out of step with them. The whole site is about 1 MB, so it only takes a few seconds anyway.

Files you delete from the project stay on the server until you delete them there. They're harmless, but tidy up now and then.

## 4. Domain and HTTPS

**Point the domain at the hosting.** When this guide was written, tokelomashiane.com didn't answer DNS lookups yet: the domain is registered but not pointed anywhere. If you bought the domain and the hosting from Absolute Hosting together, adding the domain to your hosting usually sets this up. If not, log in where you bought the domain and either:

- change the **nameservers** to the ones Absolute Hosting gives you, or
- add **A records** for `@` (the bare domain) and `www` that point to your hosting's IP address.

DNS changes can take a few hours, occasionally up to 48, to reach everyone.

**Turn on HTTPS.** In the control panel, issue a free **Let's Encrypt** certificate that covers both `tokelomashiane.com` and `www.tokelomashiane.com`. Most panels renew it automatically.

Once HTTPS works, the app does the rest: it redirects `http://` to `https://` and tells browsers to stick to HTTPS (that's HSTS). Browsers remember this for 30 days, so keep the certificate valid.

**Pick one address.** Choose `tokelomashiane.com` or `www.tokelomashiane.com` and make the other one redirect to it (Plesk calls this the "preferred domain"). Search engines then see one site instead of two copies. The CV and the social preview image use `tokelomashiane.com`, so that's the natural choice.

## 5. Check that everything works

- [ ] The home page loads over `https://`, on your phone too.
- [ ] `/projects` and a project page load, with images.
- [ ] `/cv` loads, and **Download CV** saves the PDF.
- [ ] Typing `ping` in the terminal answers "pong".
- [ ] `/this-page-does-not-exist` shows the "Page not found" page.
- [ ] `/robots.txt` and `/sitemap.xml` load and show your real domain.
- [ ] Sending the link to yourself on WhatsApp or LinkedIn shows a preview with your name. (These apps cache previews, so a change can take a while to show.)

## Troubleshooting

On the server the app runs in Production mode, so visitors (you included) see a friendly error page instead of the technical details. The table covers the usual suspects; [stdout logs](#seeing-the-real-error-stdout-logs) show the real error.

| What you see | Likely cause | What to do |
| --- | --- | --- |
| **HTTP Error 500.19** (configuration data is invalid) | The ASP.NET Core Module isn't installed for your site, or `web.config` is damaged. | Ask the host to confirm ASP.NET Core hosting is enabled on your plan. Upload `web.config` from `publish/` again. |
| **HTTP Error 500.30** (ASP.NET Core app failed to start) | The app crashed while starting, often because a file in `Data/` is missing or has a mistake. | Check that `Data/` was uploaded. Run `dotnet test` on your PC. Turn on stdout logs. |
| **HTTP Error 500.31** (failed to load the ASP.NET Core runtime) | The server doesn't have the .NET 10 runtime. | Ask the host for .NET 10, or use Plan B. |
| **HTTP Error 500.32** (failed to load the .NET host) | A self-contained build doesn't match the application pool: 64-bit build on a 32-bit pool, or the other way round. | Publish again with the other runtime (`win-x86` or `win-x64`). |
| **403.14 Forbidden**, or a list of files | IIS isn't running your app: `web.config` is missing or in the wrong folder. | Make sure `web.config` sits in the site root, next to `Portfolio.Web.dll`. |
| **404 on every page**, even the home page | The files are in the wrong folder, one level too deep or too high. | Compare the server with the layout in [step 2](#2-upload-it-the-first-time). |
| The page loads **without styling or images** | The app's `wwwroot` folder is missing, or its contents went into the site root. | Upload `wwwroot` as a folder, inside the site root. |
| **Uploads fail** on `.dll` files | The running app has them locked. | Upload `app_offline.htm` first (see [step 3](#3-upload-a-new-version)). |
| **Old content** after an update | The app is still running the old version. | Upload `app_offline.htm`, then delete it again: that restarts the app. |

### Seeing the real error: stdout logs

1. Download `web.config` from the server and open it in a text editor.
2. Change `stdoutLogEnabled="false"` to `stdoutLogEnabled="true"`, save it and upload it again.
3. Visit the site to trigger the error.
4. Look in the `logs` folder in the site root and download the newest `stdout_*.log` file. The error and the line of code that caused it are in there.
5. **Set it back to `false` afterwards.** The log files keep growing and nothing cleans them up.

No `logs` folder appeared? Create one in the site root yourself. If your control panel has file permissions, give the site write access to that folder.

## Plan B: the host doesn't have .NET 10

A **self-contained** build carries its own copy of .NET, so the server doesn't need .NET 10 installed. It still needs the ASP.NET Core Module, which any host that offers ASP.NET Core already has.

The catch: it's roughly 100 MB instead of 1 MB, and you have to match the application pool's bitness.

```powershell
powershell -ExecutionPolicy Bypass -File .\publish.ps1 -Runtime win-x64
```

Use `win-x64` for a 64-bit application pool and `win-x86` for a 32-bit one (common on shared hosting). Not sure which? Ask the host, or try one: the wrong choice shows error 500.32, and you publish again with the other.

The first self-contained build downloads the .NET runtime packages, so it needs an internet connection. Uploading works exactly the same as above.
