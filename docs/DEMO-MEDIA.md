# Demo media

22 AI-generated PNG illustrations live in `src/Bbone.Api/wwwroot/media/demo/v1/`: 12 product assets, 3 clinic assets, 6 article covers and one home hero. They depict fictional demo content, not real goods, facilities or patients.

Migration `ArticleCoverImages` adds optional cover URLs to articles and their publishing revisions. Catalogue image validation accepts HTTPS URLs and safe `/media/` paths. Only public media belongs in wwwroot; evidence remains private outside it.

After applying migrations and the existing demo fixture, run `scripts/sql/seed-demo-media.sql` against the local demo database using pgAdmin Query Tool. It runs transactionally and updates only known DEMO SKUs, slugs and clinic names. Re-running does not duplicate records or change account credentials. Keep a database backup first.

The FE proxies `/media` to the backend in Vite. In deployment, route `/media` to the API static files, or set `VITE_MEDIA_BASE_URL` to the API origin. Keep the wwwroot folder in the published application. Images use descriptive alt text, lazy loading, and a fallback when missing.
