# Implementation Plan: School/Training Center Management System

## Overview

This implementation plan breaks down the School/Training Center Management System into discrete, incremental coding tasks. The system will be built using C# .NET with Blazor for the frontend and SQL Server for data persistence. The implementation follows a layered architecture approach, starting with foundational infrastructure (multi-tenancy, authentication), then building core domain features (students, attendance, fees, exams), and finally adding advanced features (learning modules, reporting, notifications).

Each task builds on previous work, ensuring no orphaned code. Testing tasks are integrated throughout to validate functionality early and often.

## Tasks

- [ ] 1. Set up project structure and foundational infrastructure
  - Create .NET solution with projects: Domain, Application, Infrastructure, Web (Blazor), and Tests
  - Configure Entity Framework Core with SQL Server
  - Set up dependency injection and configuration management
  - Implement base entity classes (TenantEntity, audit fields)
  - Configure logging with Serilog
  - _Requirements: 7.1, 7.2, 8.6_

- [ ] 2. Implement multi-tenancy infrastructure
  - [ ] 2.1 Create Tenant entity and database table
    - Implement Tenant model with subscription tracking
    - Create TenantConfiguration and BrandingSettings models
    - Add database migration for Tenants table
    - _Requirements: 7.2, 7.5, 7.6_
  
  - [ ] 2.2 Implement tenant context and filtering
    - Create ITenantContext interface and implementation
    - Implement EF Core global query filter for TenantId
    - Create tenant resolution middleware (from subdomain or claims)
    - _Requirements: 7.1, 7.3_
  
  - [ ]* 2.3 Write property test for tenant data isolation
    - **Property 35: Tenant data isolation**
    - **Validates: Requirements 7.1, 7.3**
  
  - [ ] 2.4 Implement tenant service
    - Create ITenantService interface and TenantService implementation
    - Implement CreateTenantAsync, UpdateSubscriptionStatusAsync, UpdateBrandingAsync
    - _Requirements: 7.2, 7.4, 7.5, 7.6_
  
  - [ ]* 2.5 Write property tests for tenant management
    - **Property 36: Tenant creation and configuration**
    - **Property 37: Expired subscription access restriction**
    - **Property 38: Tenant branding customization**
    - **Property 39: Subscription tracking**
    - **Validates: Requirements 7.2, 7.4, 7.5, 7.6**

- [ ] 3. Implement authentication and authorization
  - [ ] 3.1 Configure ASP.NET Core Identity
    - Set up Identity with custom user model
    - Configure JWT token authentication
    - Implement password complexity requirements
    - Add account lockout configuration
    - _Requirements: 8.1, 8.4, 8.5_
  
  - [ ] 3.2 Implement role-based access control
    - Create roles (Administrator, Instructor, Student, Parent)
    - Implement authorization policies for each role
    - Create authorization handlers for tenant-specific access
    - _Requirements: 8.2, 8.3_
  
  - [ ] 3.3 Implement authentication audit logging
    - Create AuthenticationAudit entity and table
    - Implement audit logging middleware
    - Log all authentication attempts and authorization decisions
    - _Requirements: 8.6_
  
  - [ ]* 3.4 Write property tests for authentication and authorization
    - **Property 40: Authentication enforcement**
    - **Property 41: Role-based access control**
    - **Property 42: Password complexity validation**
    - **Property 43: Account lockout on failed authentication**
    - **Property 44: Authentication audit logging**
    - **Validates: Requirements 8.1, 8.2, 8.3, 8.4, 8.5, 8.6**

- [ ] 4. Checkpoint - Ensure infrastructure tests pass
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 5. Implement student management
  - [ ] 5.1 Create Student entity and related models
    - Implement Student, Enrollment, Document entities
    - Create database migrations
    - Add indexes for performance (TenantId, Email)
    - _Requirements: 1.1, 1.4_
  
  - [ ] 5.2 Implement student service
    - Create IStudentService interface and StudentService implementation
    - Implement RegisterStudentAsync with validation
    - Implement GetStudentByIdAsync, UpdateStudentAsync, DeactivateStudentAsync
    - Implement UploadDocumentAsync for supporting documents
    - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5_
  
  - [ ]* 5.3 Write property tests for student registration
    - **Property 1: Valid student registration creates unique records**
    - **Property 2: Invalid student registration is rejected**
    - **Property 3: Document upload during registration**
    - **Validates: Requirements 1.1, 1.2, 1.3, 1.4, 1.5**
  
  - [ ] 5.4 Implement registration notification
    - Integrate with notification service to send confirmation
    - _Requirements: 1.6_
  
  - [ ]* 5.5 Write property test for registration notification
    - **Property 4: Registration confirmation notification**
    - **Validates: Requirements 1.6**

- [ ] 6. Implement attendance tracking
  - [ ] 6.1 Create AttendanceRecord entity and table
    - Implement AttendanceRecord model with status enum
    - Add unique constraint (StudentId, Date, CourseId)
    - Create database migration with indexes
    - _Requirements: 2.1, 2.4_
  
  - [ ] 6.2 Implement attendance service
    - Create IAttendanceService interface and AttendanceService implementation
    - Implement RecordAttendanceAsync with duplicate prevention
    - Implement RecordBulkAttendanceAsync for multiple students
    - Implement CalculateAttendancePercentageAsync
    - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.6_
  
  - [ ]* 6.3 Write property tests for attendance tracking
    - **Property 5: Attendance record creation with associations**
    - **Property 6: Bulk attendance recording**
    - **Property 7: No duplicate attendance records**
    - **Property 9: Attendance percentage calculation**
    - **Validates: Requirements 2.1, 2.2, 2.3, 2.4, 2.6**
  
  - [ ] 6.4 Implement attendance reporting
    - Implement GenerateAttendanceReportAsync with filtering
    - Create AttendanceReport DTO with summary statistics
    - _Requirements: 2.5_
  
  - [ ]* 6.5 Write property test for attendance reporting
    - **Property 8: Attendance report generation**
    - **Validates: Requirements 2.5**

- [ ] 7. Implement fee management
  - [ ] 7.1 Create fee-related entities
    - Implement FeeStructure, FeeTransaction entities
    - Create enums for TransactionType, PaymentMethod, TransactionStatus
    - Create database migrations with indexes
    - _Requirements: 3.1, 3.3_
  
  - [ ] 7.2 Implement fee service
    - Create IFeeService interface and FeeService implementation
    - Implement CreateFeeStructureAsync
    - Implement RecordPaymentAsync with balance calculation
    - Implement GetStudentBalanceAsync
    - Implement negative balance prevention logic
    - _Requirements: 3.1, 3.2, 3.3, 3.4_
  
  - [ ]* 7.3 Write property tests for fee management
    - **Property 10: Fee structure association**
    - **Property 11: Automatic fee obligation generation**
    - **Property 12: Payment recording and balance update**
    - **Property 13: Negative balance prevention**
    - **Property 16: Multiple payment methods support**
    - **Validates: Requirements 3.1, 3.2, 3.3, 3.4, 3.7**
  
  - [ ] 7.4 Implement fee reporting and alerts
    - Implement GenerateFeeReportAsync
    - Implement GetStudentsWithOutstandingFeesAsync
    - Add background job to check and flag high balances
    - _Requirements: 3.5, 3.6_
  
  - [ ]* 7.5 Write property tests for fee reporting
    - **Property 14: Fee report accuracy**
    - **Property 15: Outstanding balance flagging**
    - **Validates: Requirements 3.5, 3.6**

- [ ] 8. Checkpoint - Ensure core domain tests pass
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 9. Implement examination and results management
  - [ ] 9.1 Create exam-related entities
    - Implement Exam, ExamResult, ResultAudit entities
    - Create GradingScale configuration model
    - Create database migrations with indexes
    - _Requirements: 4.1, 4.2, 4.6_
  
  - [ ] 9.2 Implement exam service
    - Create IExamService interface and ExamService implementation
    - Implement CreateExamAsync with validation
    - Implement RecordResultAsync with score validation
    - Implement grade calculation logic based on grading scale
    - Implement UpdateResultAsync with audit trail
    - _Requirements: 4.1, 4.2, 4.3, 4.6_
  
  - [ ]* 9.3 Write property tests for exam management
    - **Property 17: Exam creation validation**
    - **Property 18: Result score validation**
    - **Property 19: Grade calculation accuracy**
    - **Property 22: Result modification audit trail**
    - **Validates: Requirements 4.1, 4.2, 4.3, 4.6**
  
  - [ ] 9.4 Implement result publication and reporting
    - Implement PublishResultsAsync to make results visible
    - Implement GetStudentResultsAsync with access control
    - Implement GenerateResultReportAsync
    - _Requirements: 4.4, 4.5_
  
  - [ ]* 9.5 Write property tests for result publication
    - **Property 20: Result publication and access**
    - **Property 21: Result report generation**
    - **Validates: Requirements 4.4, 4.5**

- [ ] 10. Implement parent portal functionality
  - [ ] 10.1 Create parent-student relationship model
    - Implement ParentStudent association entity
    - Add database migration
    - _Requirements: 5.1_
  
  - [ ] 10.2 Implement parent portal service
    - Create IParentPortalService interface and implementation
    - Implement GetStudentDataAsync with parent authorization
    - Ensure data isolation (parents only see their students)
    - Implement read-only enforcement
    - _Requirements: 5.1, 5.2, 5.6_
  
  - [ ]* 10.3 Write property tests for parent portal
    - **Property 23: Parent data isolation**
    - **Property 24: Parent data visibility**
    - **Property 28: Parent read-only access**
    - **Validates: Requirements 5.1, 5.2, 5.6**
  
  - [ ] 10.4 Implement parent-instructor messaging
    - Create Message entity and table
    - Implement messaging service with bidirectional communication
    - _Requirements: 5.4_
  
  - [ ]* 10.5 Write property test for messaging
    - **Property 26: Parent-instructor messaging**
    - **Validates: Requirements 5.4**
  
  - [ ] 10.6 Implement parent authentication and notifications
    - Configure parent role authentication
    - Integrate result publication with parent notifications
    - _Requirements: 5.3, 5.5_
  
  - [ ]* 10.7 Write property tests for parent authentication and notifications
    - **Property 25: Parent notification on new results**
    - **Property 27: Parent portal authentication**
    - **Validates: Requirements 5.3, 5.5**

- [ ] 11. Implement online learning modules
  - [ ] 11.1 Create learning module entities
    - Implement LearningModule, ModuleContent, StudentProgress entities
    - Add prerequisite relationship support
    - Create database migrations with indexes
    - _Requirements: 6.1, 6.2, 6.4_
  
  - [ ] 11.2 Implement learning module service
    - Create ILearningModuleService interface and implementation
    - Implement CreateModuleAsync with course association
    - Implement UploadContentAsync supporting multiple formats
    - Implement CheckPrerequisitesAsync with circular dependency detection
    - _Requirements: 6.1, 6.2, 6.4, 6.6_
  
  - [ ]* 11.3 Write property tests for module management
    - **Property 29: Learning module content upload**
    - **Property 30: Module organization in courses**
    - **Property 32: Module prerequisite enforcement**
    - **Property 34: Content format support**
    - **Validates: Requirements 6.1, 6.2, 6.4, 6.6**
  
  - [ ] 11.4 Implement progress tracking
    - Implement RecordProgressAsync to update student progress
    - Implement CompleteModuleAsync with instructor notification
    - _Requirements: 6.3, 6.5_
  
  - [ ]* 11.5 Write property tests for progress tracking
    - **Property 31: Student progress tracking**
    - **Property 33: Module completion notification**
    - **Validates: Requirements 6.3, 6.5**

- [ ] 12. Checkpoint - Ensure feature tests pass
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 13. Implement notification system
  - [ ] 13.1 Create notification infrastructure
    - Implement Notification entity and table
    - Create NotificationPreferences entity
    - Implement notification queue with retry logic
    - _Requirements: 11.1, 11.5, 11.6_
  
  - [ ] 13.2 Implement notification service
    - Create INotificationService interface and implementation
    - Implement SendNotificationAsync with channel selection
    - Implement multi-channel support (email, SMS, in-app)
    - Implement preference checking and opt-out respect
    - Implement retry logic with exponential backoff
    - _Requirements: 11.1, 11.2, 11.3, 11.4, 11.5_
  
  - [ ]* 13.3 Write property tests for notification system
    - **Property 55: Event-triggered notification generation**
    - **Property 56: Multi-channel notification support**
    - **Property 57: Notification preference respect**
    - **Property 58: Notification retry logic**
    - **Validates: Requirements 11.1, 11.2, 11.3, 11.4, 11.5**
  
  - [ ] 13.4 Implement notification history
    - Implement GetUserNotificationsAsync
    - Implement MarkAsReadAsync
    - _Requirements: 11.6_
  
  - [ ]* 13.5 Write property test for notification history
    - **Property 59: Notification history maintenance**
    - **Validates: Requirements 11.6**
  
  - [ ] 13.6 Integrate notifications across features
    - Wire notification service into student registration
    - Wire into exam result publication
    - Wire into fee alerts
    - Wire into learning module completion
    - _Requirements: 1.6, 3.6, 4.4, 5.3, 6.5_

- [ ] 14. Implement reporting and analytics
  - [ ] 14.1 Create report service infrastructure
    - Create IReportService interface
    - Implement base report generation logic
    - Implement filtering and parameter handling
    - _Requirements: 9.1, 9.2_
  
  - [ ] 14.2 Implement report export functionality
    - Integrate PDF generation library (e.g., QuestPDF)
    - Integrate Excel generation library (e.g., EPPlus)
    - Implement export methods for both formats
    - _Requirements: 9.3_
  
  - [ ]* 14.3 Write property test for report export
    - **Property 46: Report export format support**
    - **Validates: Requirements 9.3**
  
  - [ ] 14.4 Implement visual analytics
    - Integrate charting library (e.g., Chart.js for Blazor)
    - Implement chart generation for key metrics
    - _Requirements: 9.4_
  
  - [ ]* 14.5 Write property tests for reporting
    - **Property 45: Report filtering functionality**
    - **Property 47: Visual analytics generation**
    - **Property 48: Report generation performance**
    - **Validates: Requirements 9.2, 9.4, 9.5**
  
  - [ ] 14.6 Implement scheduled reports
    - Create background job for report scheduling
    - Implement report delivery via email
    - Use Hangfire or similar for job scheduling
    - _Requirements: 9.6_
  
  - [ ]* 14.7 Write property test for scheduled reports
    - **Property 49: Scheduled report automation**
    - **Validates: Requirements 9.6**

- [ ] 15. Implement data backup and recovery
  - [ ] 15.1 Create backup service
    - Create IBackupService interface and implementation
    - Implement PerformBackupAsync using SQL Server backup commands
    - Implement backup file encryption with AES-256
    - Configure backup storage location
    - _Requirements: 10.1, 10.2, 10.6_
  
  - [ ]* 15.2 Write property tests for backup operations
    - **Property 50: Automated daily backups**
    - **Property 54: Backup encryption**
    - **Validates: Requirements 10.1, 10.6**
  
  - [ ] 15.3 Implement backup verification and retention
    - Implement VerifyBackupIntegrityAsync
    - Implement CleanupOldBackupsAsync with retention policy
    - Create background job for daily backup execution
    - _Requirements: 10.3, 10.4_
  
  - [ ]* 15.4 Write property tests for backup management
    - **Property 51: Backup integrity verification**
    - **Property 52: Backup retention policy**
    - **Validates: Requirements 10.3, 10.4**
  
  - [ ] 15.5 Implement data restoration
    - Implement RestoreFromBackupAsync
    - Add restoration validation and rollback capability
    - _Requirements: 10.5_
  
  - [ ]* 15.6 Write property test for data restoration
    - **Property 53: Data restoration performance**
    - **Validates: Requirements 10.5**

- [ ] 16. Implement performance optimizations
  - [ ] 16.1 Implement caching layer
    - Configure distributed cache (Redis or in-memory)
    - Implement caching for tenant configuration
    - Implement caching for user roles and permissions
    - Implement caching for frequently accessed course lists
    - Add cache invalidation logic
    - _Requirements: 12.4_
  
  - [ ]* 16.2 Write property test for caching
    - **Property 60: Caching implementation**
    - **Validates: Requirements 12.4**
  
  - [ ] 16.3 Implement performance monitoring
    - Integrate Application Insights or similar monitoring
    - Configure performance metric collection
    - Implement alerting for threshold violations
    - _Requirements: 12.6_
  
  - [ ]* 16.4 Write property test for performance monitoring
    - **Property 61: Performance monitoring and alerting**
    - **Validates: Requirements 12.6**

- [ ] 17. Implement Blazor UI components
  - [ ] 17.1 Create shared layout and navigation
    - Implement main layout with tenant branding support
    - Create navigation menu with role-based visibility
    - Implement responsive design
    - _Requirements: 7.5_
  
  - [ ] 17.2 Implement student management UI
    - Create student registration form with validation
    - Create student list and detail views
    - Implement document upload UI
    - _Requirements: 1.1, 1.2, 1.3, 1.5_
  
  - [ ] 17.3 Implement attendance tracking UI
    - Create attendance marking interface
    - Implement bulk attendance entry
    - Create attendance report viewer
    - _Requirements: 2.1, 2.2, 2.5_
  
  - [ ] 17.4 Implement fee management UI
    - Create fee structure configuration interface
    - Create payment recording form
    - Create fee report and balance viewer
    - _Requirements: 3.1, 3.3, 3.5_
  
  - [ ] 17.5 Implement exam and results UI
    - Create exam creation form
    - Create result entry interface
    - Create result publication controls
    - Create result report viewer
    - _Requirements: 4.1, 4.2, 4.4, 4.5_
  
  - [ ] 17.6 Implement parent portal UI
    - Create parent dashboard showing student information
    - Create messaging interface
    - Implement notification display
    - _Requirements: 5.1, 5.2, 5.3, 5.4_
  
  - [ ] 17.7 Implement learning module UI
    - Create module creation and content upload interface
    - Create student learning module viewer
    - Implement progress tracking display
    - _Requirements: 6.1, 6.2, 6.3_
  
  - [ ] 17.8 Implement reporting and analytics UI
    - Create report parameter selection interface
    - Implement report viewer with export options
    - Create analytics dashboard with charts
    - _Requirements: 9.1, 9.2, 9.3, 9.4_

- [ ] 18. Implement error handling and global middleware
  - [ ] 18.1 Create Result pattern implementation
    - Implement Result<T> class with success/failure states
    - Create Error and ValidationError classes
    - _Requirements: All_
  
  - [ ] 18.2 Implement global exception handling middleware
    - Create exception handling middleware
    - Implement error logging with correlation IDs
    - Map exceptions to appropriate HTTP status codes
    - Ensure tenant isolation in error messages
    - _Requirements: All_
  
  - [ ]* 18.3 Write unit tests for error handling
    - Test each error category (validation, auth, not found, conflict, server)
    - Test tenant isolation in error responses
    - Test error logging

- [ ] 19. Final checkpoint and integration testing
  - [ ] 19.1 Run all property tests
    - Execute all 61 property tests
    - Verify minimum 100 iterations per test
    - Fix any failures
  
  - [ ] 19.2 Run all unit tests
    - Execute complete unit test suite
    - Verify code coverage meets 80% minimum
    - Fix any failures
  
  - [ ]* 19.3 Perform integration testing
    - Test complete workflows (registration → enrollment → fees → exams)
    - Test multi-tenancy isolation with multiple tenants
    - Test background jobs and scheduled tasks
    - Test notification delivery across channels
  
  - [ ]* 19.4 Perform security testing
    - Test authentication and authorization across all endpoints
    - Test tenant isolation with cross-tenant access attempts
    - Verify password complexity enforcement
    - Test account lockout mechanism
  
  - [ ] 19.5 Final checkpoint
    - Ensure all tests pass, ask the user if questions arise.

## Notes

- Tasks marked with `*` are optional and can be skipped for faster MVP delivery
- Each task references specific requirements for traceability
- Property tests validate universal correctness properties with minimum 100 iterations
- Unit tests validate specific examples, edge cases, and error conditions
- The implementation follows a layered architecture: Domain → Application → Infrastructure → Web
- Multi-tenancy and authentication are foundational and must be completed first
- Core domain features (students, attendance, fees, exams) are built next
- Advanced features (learning modules, reporting, notifications) are added last
- UI implementation happens after backend services are complete and tested
- Checkpoints ensure incremental validation throughout development
