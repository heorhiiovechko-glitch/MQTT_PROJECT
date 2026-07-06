# WindOps Windows Server Setup Checklist
# Run sections manually on the test VPS (103)

Write-Host "=== WindOps Phase 1 Setup ===" -ForegroundColor Cyan

Write-Host "`n1. Install Node.js 20 LTS from https://nodejs.org" -ForegroundColor Yellow
Write-Host "2. Install Docker Desktop OR PostgreSQL 16 + TimescaleDB + EMQX 5" -ForegroundColor Yellow
Write-Host "3. Clone/copy project to C:\WindOps" -ForegroundColor Yellow

Write-Host "`n4. Start database + broker (Docker):" -ForegroundColor Green
Write-Host "   cd C:\WindOps\backend"
Write-Host "   docker compose up -d"

Write-Host "`n5. Backend:" -ForegroundColor Green
Write-Host "   copy .env.example .env"
Write-Host "   npm install"
Write-Host "   npm run migrate"
Write-Host "   npm run build"
Write-Host "   npm start"

Write-Host "`n6. EMQX dashboard: http://SERVER_IP:18083" -ForegroundColor Green
Write-Host "   - Create user windops_ingest (backend subscriber)"
Write-Host "   - Create device credentials per IMEI"
Write-Host "   - Enable TLS on 8883 for production devices"

Write-Host "`n7. Firewall:" -ForegroundColor Green
Write-Host "   - Allow TCP 3001 (dashboard API)"
Write-Host "   - Allow TCP 8883 (MQTT TLS)"
Write-Host "   - Do NOT expose 5432 publicly"

Write-Host "`n8. Dashboard:" -ForegroundColor Green
Write-Host "   cd C:\WindOps\windflow-vision-main"
Write-Host "   copy .env.example .env"
Write-Host "   Set VITE_WINDOPS_API_URL=http://SERVER_IP:3001"
Write-Host "   npm install && npm run build"

Write-Host "`n9. Test:" -ForegroundColor Green
Write-Host "   npm run publish:sample  (in backend folder)"
Write-Host "   curl http://127.0.0.1:3001/api/turbines"

Write-Host "`nDone checklist printed." -ForegroundColor Cyan
