# Smukk Tools

A lightweight GitHub Pages tool directory with a GitHub-backed admin panel.

## Publish the website

1. Upload all project files to the root of your GitHub repository (usually the `main` branch).
2. Make the repository public if you want the website to be publicly accessible.
3. Open **Settings → Pages**.
4. Under **Build and deployment**, select **Deploy from a branch**, choose `main` and `/ (root)`.
5. Open `https://YOUR-USERNAME.github.io/REPOSITORY/`.

For a repository named `YOUR-USERNAME.github.io`, the site is available at `https://YOUR-USERNAME.github.io/`.

## Add downloadable tools

1. Open your repository's **Releases** page.
2. Create a release and upload the files as release assets.
3. Open your website's `admin.html` page.
4. Enter the repository owner, repository name and a fine-grained personal access token.
5. The token must be limited to this repository and have **Contents: Read and write** permission.
6. Connect, choose a release asset (or paste a GitHub Release URL), fill in the details and save.

## Security notes

- The token is entered directly into the admin page and is not written to project files or local storage.
- Use a fine-grained token restricted to this one repository, grant only the required permission, and set an expiry date.
- Do not share the token or commit it to Git.
- The admin page is not an authentication system. Anyone who has a valid token with the required repository permission can make changes.
- Review scripts before running downloaded files.

## Project files

- `index.html` — public website
- `style.css` — shared visual design and responsive layout
- `app.js` — search, category filters and tool cards
- `admin.html` / `admin.js` — GitHub repository admin panel
- `programs.json` — published tool metadata
