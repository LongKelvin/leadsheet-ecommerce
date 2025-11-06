# Implementation Roadmap - Production-Ready Architecture

**Date**: November 6, 2025  
**Branch**: `feature/sheet-image-service`  
**Status**: 🚧 **IN PROGRESS**

---

## 📋 **Overview**

This roadmap tracks the implementation of the production-ready architecture with:
- ✅ 202 Accepted pattern for async thumbnail uploads
- ✅ Internal Gateway for service mesh readiness
- ✅ Required publicUrl in events
- ✅ URL caching in database
- ✅ Zero frontend latency

---

## 🎯 **Implementation Phases**

### **Phase 1: FileStorageService Updates** ⏰ **CURRENT PHASE**

**Objective**: Add GetPublicUrlAsync, update Upload handler with 201/202 logic, add publicUrl to events

**Tasks**:
- [ ] **Task 1.1**: Add `GetPublicUrlAsync()` method to `IFileStorageService` interface
- [ ] **Task 1.2**: Implement `GetPublicUrlAsync()` in `MinioFileStorageService`
- [ ] **Task 1.3**: Add `PublicUrl` property to `FileUploadedIntegrationEvent`
- [ ] **Task 1.4**: Update `UploadFileHandler` to generate publicUrl and return 201/202
- [ ] **Task 1.5**: Database migration: Add `public_url` column to `stored_files` table
- [ ] **Task 1.6**: Unit tests for GetPublicUrlAsync and Upload handler

**Files to Modify**:
- `FileStorageService.Domain/Interfaces/IFileStorageService.cs`
- `FileStorageService.Infrastructure/Storage/MinIO/MinioFileStorageService.cs`
- `FileStorageService.Application/Events/IntegrationEvents.cs`
- `FileStorageService.Application/Features/Files/Upload/UploadFileHandler.cs`
- `FileStorageService.Infrastructure/Persistence/Configurations/FileMetadataConfiguration.cs`
- Add new migration file

**Estimated Time**: 4-6 hours

**Success Criteria**:
- [ ] GetPublicUrlAsync returns valid MinIO URL
- [ ] Upload handler returns 201 for purpose="main"
- [ ] Upload handler returns 202 for purpose="thumbnail"
- [ ] FileUploadedIntegrationEvent includes publicUrl
- [ ] Database schema has public_url column
- [ ] All tests pass

---

### **Phase 2: LeadService Updates** ⏰ **NEXT PHASE**

**Objective**: Cache publicUrl in database, update event handler

**Tasks**:
- [ ] **Task 2.1**: Add URL fields to `LeadSheet` entity (`MainFileUrl`, `ThumbnailUrl`, `AudioPreviewUrl`)
- [ ] **Task 2.2**: Add URL fields to `LeadSheetResponseDto`
- [ ] **Task 2.3**: Update `LeadSheetMapper` to include URL fields
- [ ] **Task 2.4**: Update `FileUploadedIntegrationEventHandler` to cache publicUrl
- [ ] **Task 2.5**: Database migration: Add URL columns to `leadsheets` table
- [ ] **Task 2.6**: Unit tests for event handler URL caching

**Files to Modify**:
- `LeadService.Domain/Entities/LeadSheet.cs`
- `LeadService.Application/DTOs/LeadSheetResponseDto.cs`
- `LeadService.Application/Mappers/LeadSheetMapper.cs`
- `LeadService.Infrastructure/Consumers/FileUploadedIntegrationEventHandler.cs`
- `LeadService.Infrastructure/Persistence/Configurations/LeadSheetConfiguration.cs`
- Add new migration file

**Estimated Time**: 3-4 hours

**Success Criteria**:
- [ ] LeadSheet entity has URL properties
- [ ] Event handler populates ThumbnailUrl from publicUrl
- [ ] Database schema has URL columns
- [ ] DTOs include URL fields
- [ ] All tests pass

---

### **Phase 3: SheetImageService Updates** ⏰ **PENDING**

**Objective**: Update consumer with 202 acceptance pattern, configure Internal Gateway URL

**Tasks**:
- [ ] **Task 3.1**: Update `leadsheet_consumer.py` to accept 202 status code
- [ ] **Task 3.2**: Add `INTERNAL_GATEWAY_URL` environment variable
- [ ] **Task 3.3**: Update HTTP client to use gateway URL instead of direct FileStorageService
- [ ] **Task 3.4**: Add timeout handling (30s)
- [ ] **Task 3.5**: Update tests to verify 202 acceptance
- [ ] **Task 3.6**: Update .env.example with gateway URL

**Files to Modify**:
- `SheetImageService/app/consumers/leadsheet_consumer.py`
- `SheetImageService/app/core/config.py`
- `SheetImageService/.env.example`
- `SheetImageService/tests/integration/test_pdf_processing_workflow.py`

**Estimated Time**: 2-3 hours

**Success Criteria**:
- [ ] Consumer accepts both 201 and 202 status codes
- [ ] HTTP client uses INTERNAL_GATEWAY_URL
- [ ] Timeout set to 30 seconds
- [ ] Tests verify 202 acceptance
- [ ] All tests pass

---

### **Phase 4: Infrastructure Setup** ⏰ **PENDING**

**Objective**: Deploy Internal Gateway (Istio VirtualService or Docker network)

**Tasks**:
- [ ] **Task 4.1**: Create `k8s/istio/filestorage-virtualservice.yaml` (production)
- [ ] **Task 4.2**: Update `docker-compose.services.yml` with internal gateway network (development)
- [ ] **Task 4.3**: Configure service DNS (filestorage.internal)
- [ ] **Task 4.4**: Test service mesh connectivity
- [ ] **Task 4.5**: Verify retry logic (3 attempts)

**Files to Create/Modify**:
- `k8s/istio/filestorage-virtualservice.yaml` (NEW)
- `k8s/istio/filestorage-destinationrule.yaml` (NEW)
- `devops/docker-compose.services.yml` (UPDATE)

**Estimated Time**: 2-3 hours

**Success Criteria**:
- [ ] Istio VirtualService deployed (production)
- [ ] Docker internal network configured (development)
- [ ] SheetImageService can reach FileStorageService via gateway
- [ ] Retry logic works (3 attempts with backoff)
- [ ] Connection tests pass

---

### **Phase 5: Frontend Updates** ⏰ **PENDING**

**Objective**: Update frontend to use cached URLs from LeadService

**Tasks**:
- [ ] **Task 5.1**: Update `LeadSheet` TypeScript model with URL fields
- [ ] **Task 5.2**: Update components to use `thumbnailUrl` instead of FileStorageService API
- [ ] **Task 5.3**: Add lazy loading for images
- [ ] **Task 5.4**: Add error handling with placeholder fallback
- [ ] **Task 5.5**: Remove old FileStorageService HTTP calls from frontend

**Files to Modify**:
- `frontend/src/app/models/leadsheet.model.ts`
- `frontend/src/app/components/leadsheet-card/leadsheet-card.component.html`
- `frontend/src/app/components/leadsheet-card/leadsheet-card.component.ts`
- `frontend/src/app/services/leadsheet.service.ts`

**Estimated Time**: 2-3 hours

**Success Criteria**:
- [ ] LeadSheet model has thumbnailUrl, mainFileUrl, audioPreviewUrl
- [ ] Components use cached URLs
- [ ] Lazy loading implemented
- [ ] Placeholder shown on image error
- [ ] Zero FileStorageService API calls during page load

---

### **Phase 6: End-to-End Testing** ⏰ **PENDING**

**Objective**: Verify complete workflow from upload to frontend display

**Tasks**:
- [ ] **Task 6.1**: Create bash test script for end-to-end workflow
- [ ] **Task 6.2**: Test PDF upload → thumbnail generation → URL caching → frontend display
- [ ] **Task 6.3**: Verify 202 Accepted responses
- [ ] **Task 6.4**: Verify publicUrl in events
- [ ] **Task 6.5**: Load test: 10,000 leadsheets page load
- [ ] **Task 6.6**: Measure performance metrics

**Files to Create**:
- `devops/scripts/test-end-to-end.sh` (NEW)
- `devops/scripts/load-test.sh` (NEW)

**Estimated Time**: 3-4 hours

**Success Criteria**:
- [ ] Complete workflow works end-to-end
- [ ] 202 Accepted on thumbnail upload
- [ ] PublicUrl in every FileUploadedIntegrationEvent
- [ ] LeadSheet.ThumbnailUrl populated in database
- [ ] Frontend loads 10,000 thumbnails in <1 second
- [ ] SheetImageService works when FileStorageService restarts

---

### **Phase 7: Monitoring Setup** ⏰ **PENDING**

**Objective**: Deploy Prometheus metrics and Grafana dashboards

**Tasks**:
- [ ] **Task 7.1**: Add Prometheus metrics to FileStorageService (upload duration, event publishing)
- [ ] **Task 7.2**: Add Prometheus metrics to SheetImageService (generation time, success rate)
- [ ] **Task 7.3**: Create Grafana dashboard JSON
- [ ] **Task 7.4**: Deploy Prometheus and Grafana to monitoring namespace
- [ ] **Task 7.5**: Set up alerts for failures

**Files to Create/Modify**:
- `FileStorageService.Infrastructure/Metrics/MetricsCollector.cs` (NEW)
- `SheetImageService/app/metrics.py` (NEW)
- `k8s/monitoring/grafana-dashboard-thumbnails.json` (NEW)
- `k8s/monitoring/prometheus-rules-thumbnails.yaml` (NEW)

**Estimated Time**: 3-4 hours

**Success Criteria**:
- [ ] Prometheus collects metrics from all services
- [ ] Grafana dashboard shows upload duration, generation time, success rate
- [ ] Alerts fire on failures
- [ ] Metrics visible in Grafana UI

---

### **Phase 8: Production Deployment** ⏰ **PENDING**

**Objective**: Deploy to staging, verify, then production

**Tasks**:
- [ ] **Task 8.1**: Deploy to staging environment
- [ ] **Task 8.2**: Run smoke tests in staging
- [ ] **Task 8.3**: Monitor metrics for 24 hours
- [ ] **Task 8.4**: Deploy to production (canary deployment)
- [ ] **Task 8.5**: Gradual rollout (10% → 50% → 100%)
- [ ] **Task 8.6**: Verify performance targets

**Files to Modify**:
- `devops/scripts/deploy-staging.sh`
- `devops/scripts/deploy-production.sh`

**Estimated Time**: 4-6 hours (including monitoring)

**Success Criteria**:
- [ ] Staging deployment successful
- [ ] All smoke tests pass
- [ ] Production canary deployment successful
- [ ] Performance targets met (see below)
- [ ] Zero production incidents

---

## 📊 **Performance Targets**

| Metric | Target | Current | Status |
|--------|--------|---------|--------|
| Thumbnail generation time | <3s | TBD | ⏳ Pending |
| Upload response time (202) | <100ms | TBD | ⏳ Pending |
| Frontend page load (1000 items) | <1s | TBD | ⏳ Pending |
| Event propagation latency | <500ms | TBD | ⏳ Pending |
| Zero FileStorageService calls on page load | Yes | TBD | ⏳ Pending |

---

## ✅ **Success Checklist**

### **Architecture Validation**
- [ ] FileStorageService returns 201 for frontend uploads
- [ ] FileStorageService returns 202 for SheetImageService uploads
- [ ] All FileUploadedIntegrationEvent messages include publicUrl
- [ ] LeadService caches URLs in database
- [ ] Internal Gateway routes SheetImageService to FileStorageService
- [ ] Istio VirtualService has 3 retry attempts

### **Performance Validation**
- [ ] Thumbnail generation time: <3 seconds
- [ ] Upload response time (202): <100ms
- [ ] Frontend page load (1000 items): <1 second
- [ ] Event propagation latency: <500ms
- [ ] Zero FileStorageService API calls during frontend rendering

### **Resilience Validation**
- [ ] SheetImageService continues working when FileStorageService is slow
- [ ] SheetImageService continues working when FileStorageService restarts
- [ ] No cascading failures between services
- [ ] Retry logic works (3 attempts with backoff)
- [ ] Graceful degradation (placeholder images on error)

---

## 📝 **Progress Tracking**

| Phase | Status | Start Date | Completion Date | Notes |
|-------|--------|-----------|-----------------|-------|
| Phase 1: FileStorageService | 🚧 In Progress | Nov 6, 2025 | TBD | Starting implementation |
| Phase 2: LeadService | ⏳ Pending | TBD | TBD | |
| Phase 3: SheetImageService | ⏳ Pending | TBD | TBD | |
| Phase 4: Infrastructure | ⏳ Pending | TBD | TBD | |
| Phase 5: Frontend | ⏳ Pending | TBD | TBD | |
| Phase 6: Testing | ⏳ Pending | TBD | TBD | |
| Phase 7: Monitoring | ⏳ Pending | TBD | TBD | |
| Phase 8: Deployment | ⏳ Pending | TBD | TBD | |

---

## 🚀 **Current Focus: Phase 1 - FileStorageService Updates**

**Next Immediate Actions**:
1. Add `GetPublicUrlAsync()` method to `IFileStorageService` interface
2. Implement `GetPublicUrlAsync()` in `MinioFileStorageService`
3. Add `PublicUrl` property to `FileUploadedIntegrationEvent`
4. Update `UploadFileHandler` to generate publicUrl

**Commands to Run**:
```powershell
# Navigate to FileStorageService
cd src/backend/FileStorageService

# Run tests to verify current state
dotnet test

# Build to check for compilation errors
dotnet build
```

---

## 📚 **Reference Documents**

- [PRODUCTION_READY_IMPLEMENTATION.md](./PRODUCTION_READY_IMPLEMENTATION.md) - Complete implementation guide
- [WORKFLOW_ANALYSIS_AND_INTEGRATION_PLAN.md](./WORKFLOW_ANALYSIS_AND_INTEGRATION_PLAN.md) - Workflow diagrams
- [ARCHITECTURE_REVIEW_SUMMARY.md](./ARCHITECTURE_REVIEW_SUMMARY.md) - Design validation

---

**Last Updated**: November 6, 2025  
**Updated By**: Implementation Team  
**Next Review**: After Phase 1 completion
