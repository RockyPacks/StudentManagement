# Design Document: Authentication and Dynamic UI Generation System

## Overview

This system provides a multi-tenant training management platform with profession-specific authentication and AI-powered dynamic UI generation. The architecture separates concerns between authentication (ASP.NET Core Identity), data persistence (SQL Server with unified schema), tenant isolation, and intelligent UI generation (Gemini API).

The key innovation is maintaining a single, consistent database schema while providing profession-tailored user experiences through dynamic UI generation. This approach ensures maintainability and scalability while delivering personalized interfaces for diverse training professions.

## Architecture

### High-Level Architecture

```mermaid
graph TB
    Client[Web Client]
    API[ASP.NET Core API]
    Auth[Authentication Service]
    Identity[(ASP.NET Core Identity)]
    UIGen[UI Generation Service]
    Gemini[Gemini API]
    Cache[UI Cache]
    DB[(SQL Server)]
    Tenant[Tenant Context Service]
    
    Client -->|HTTPS| API
    API --> Auth
    API --> UIGen
    API --> Tenant
    Auth --> Identity
    Identity --> DB
    UIGen --> Gemini
    UIGen --> Cache
    Tenant --> DB
    API --> DB
```

### Component Layers

1. **Presentation Layer**: Web client (React or Blazor) consuming REST API
2. **API Layer**: ASP.NET Core Web API with authentication middleware
3. **Service Layer**: Authentication, UI Generation, Tenant Context services
4. **Data Layer**: Entity Framework Core with SQL Server
5. **External Integration**: Gemini API for AI-powered UI generation

### Multi-Tenant Strategy

The system uses a **shared database, shared schema** approach with tenant discrimination through a TenantId column. This provides:
- Cost efficiency (single database)
- Simplified maintenance
- Consistent schema across professions
- Row-level security through query filters

## Components and Interfaces

### 1. Authentication Service

**Responsibilities**:
- User registration and login
- Password validation and hashing
- Session token generation
- Integration with ASP.NET Core Identity

**Interface**:
```csharp
public interface IAuthenticationService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request);
    Task<AuthResult> LoginAsync(LoginRequest request);
    Task<bool> LogoutAsync(string userId);
    Task<bool> ValidateSessionAsync(string token);
    Task<User> GetCurrentUserAsync(string token);
}

public class RegisterRequest
{
    public string Email { get; set; }
    public string Password { get; set; }
    public string Username { get; set; }
}

public class LoginRequest
{
    public string Email { get; set; }
    public string Password { get; set; }
}

public class AuthResult
{
    public bool Success { get; set; }
    public string Token { get; set; }
    public string UserId { get; set; }
    public List<string> Errors { get; set; }
    public bool RequiresProfessionSelection { get; set; }
}
```

**Implementation Notes**:
- Uses ASP.NET Core Identity UserManager and SignInManager
- JWT tokens for stateless authentication
- Password requirements: min 8 chars, uppercase, lowercase, number, special char
- Session expiry: 30 minutes sliding expiration

### 2. Profession Selection Service

**Responsibilities**:
- Manage training profession options
- Store user profession selection
- Validate profession choices
- Initialize tenant context

**Interface**:
```csharp
public interface IProfessionService
{
    Task<List<TrainingProfession>> GetAvailableProfessionsAsync();
    Task<bool> SetUserProfessionAsync(string userId, string professionId);
    Task<TrainingProfession> GetUserProfessionAsync(string userId);
    Task<bool> HasSelectedProfessionAsync(string userId);
}

public class TrainingProfession
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public ProfessionMetadata Metadata { get; set; }
}

public class ProfessionMetadata
{
    public Dictionary<string, string> Terminology { get; set; }
    public List<string> CoreFeatures { get; set; }
    public Dictionary<string, string> WorkflowMappings { get; set; }
}
```

### 3. UI Generation Service

**Responsibilities**:
- Generate profession-tailored UI components
- Integrate with Gemini API
- Cache generated UI
- Provide fallback templates
- Adapt terminology and workflows

**Interface**:
```csharp
public interface IUIGenerationService
{
    Task<UIDefinition> GenerateUIAsync(string professionId, string componentType);
    Task<UIDefinition> GetCachedUIAsync(string professionId, string componentType);
    Task InvalidateCacheAsync(string professionId);
    Task<UIDefinition> GetFallbackUIAsync(string professionId, string componentType);
}

public class UIDefinition
{
    public string ComponentType { get; set; }
    public string ProfessionId { get; set; }
    public Dictionary<string, string> Labels { get; set; }
    public List<UIField> Fields { get; set; }
    public List<NavigationItem> Navigation { get; set; }
    public Dictionary<string, string> HelpText { get; set; }
    public DateTime GeneratedAt { get; set; }
    public string CacheKey { get; set; }
}

public class UIField
{
    public string Name { get; set; }
    public string Label { get; set; }
    public string Type { get; set; }
    public bool Required { get; set; }
    public string Placeholder { get; set; }
    public string ValidationRule { get; set; }
}

public class NavigationItem
{
    public string Label { get; set; }
    public string Route { get; set; }
    public string Icon { get; set; }
    public int Order { get; set; }
}
```

### 4. Gemini API Client

**Responsibilities**:
- Authenticate with Gemini API
- Send UI generation requests
- Parse and validate responses
- Handle rate limiting and retries
- Implement circuit breaker pattern

**Interface**:
```csharp
public interface IGeminiClient
{
    Task<GeminiResponse> GenerateUIContentAsync(GeminiRequest request);
    Task<bool> IsAvailableAsync();
}

public class GeminiRequest
{
    public string Prompt { get; set; }
    public string ProfessionContext { get; set; }
    public string ComponentType { get; set; }
    public Dictionary<string, object> Parameters { get; set; }
}

public class GeminiResponse
{
    public bool Success { get; set; }
    public string Content { get; set; }
    public Dictionary<string, object> Metadata { get; set; }
    public string Error { get; set; }
}
```

**Implementation Notes**:
- API Key: AIzaSyAhOjGTofX8898KEg3ZH9VVFzUJjKhIGIs (store in configuration)
- Timeout: 5 seconds
- Retry policy: 3 attempts with exponential backoff (1s, 2s, 4s)
- Circuit breaker: Open after 5 consecutive failures, half-open after 30s
- Rate limiting: Track requests per minute to stay within quota

### 5. Tenant Context Service

**Responsibilities**:
- Resolve current tenant from user context
- Apply tenant filters to queries
- Enforce data isolation
- Audit cross-tenant access attempts

**Interface**:
```csharp
public interface ITenantContextService
{
    Task<string> GetCurrentTenantIdAsync();
    Task<TenantInfo> GetTenantInfoAsync(string tenantId);
    IQueryable<T> ApplyTenantFilter<T>(IQueryable<T> query) where T : ITenantEntity;
    Task LogAccessAttemptAsync(string userId, string tenantId, bool allowed);
}

public class TenantInfo
{
    public string TenantId { get; set; }
    public string ProfessionId { get; set; }
    public string ProfessionName { get; set; }
    public bool IsActive { get; set; }
}

public interface ITenantEntity
{
    string TenantId { get; set; }
}
```

### 6. Cache Service

**Responsibilities**:
- Store generated UI definitions
- Implement cache invalidation strategies
- Provide cache statistics
- Support distributed caching for scalability

**Interface**:
```csharp
public interface ICacheService
{
    Task<T> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan expiration);
    Task RemoveAsync(string key);
    Task RemoveByPatternAsync(string pattern);
    Task<bool> ExistsAsync(string key);
}
```

**Implementation Notes**:
- Use IDistributedCache (Redis or SQL Server distributed cache)
- Cache key format: `ui:{professionId}:{componentType}`
- Default expiration: 24 hours
- Invalidation triggers: Profession metadata updates, manual refresh

## Data Models

### Database Schema

The schema uses a unified structure with tenant discrimination:

```sql
-- ASP.NET Core Identity Tables (standard)
-- AspNetUsers, AspNetRoles, AspNetUserRoles, etc.

-- Extended User Profile
CREATE TABLE UserProfiles (
    UserId NVARCHAR(450) PRIMARY KEY,
    ProfessionId NVARCHAR(50) NOT NULL,
    TenantId NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NOT NULL,
    FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id)
);

-- Training Professions
CREATE TABLE TrainingProfessions (
    Id NVARCHAR(50) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500),
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL
);

-- Profession Metadata (for UI generation context)
CREATE TABLE ProfessionMetadata (
    Id INT PRIMARY KEY IDENTITY,
    ProfessionId NVARCHAR(50) NOT NULL,
    MetadataKey NVARCHAR(100) NOT NULL,
    MetadataValue NVARCHAR(MAX) NOT NULL,
    FOREIGN KEY (ProfessionId) REFERENCES TrainingProfessions(Id),
    UNIQUE (ProfessionId, MetadataKey)
);

-- UI Cache (optional - can use Redis instead)
CREATE TABLE UICache (
    CacheKey NVARCHAR(200) PRIMARY KEY,
    ProfessionId NVARCHAR(50) NOT NULL,
    ComponentType NVARCHAR(100) NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    ExpiresAt DATETIME2 NOT NULL,
    FOREIGN KEY (ProfessionId) REFERENCES TrainingProfessions(Id)
);

-- Generic Training Data (examples of unified schema)
CREATE TABLE Participants (
    Id INT PRIMARY KEY IDENTITY,
    TenantId NVARCHAR(50) NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(255),
    Phone NVARCHAR(50),
    EnrollmentDate DATETIME2 NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NOT NULL,
    INDEX IX_Participants_TenantId (TenantId)
);

CREATE TABLE Programs (
    Id INT PRIMARY KEY IDENTITY,
    TenantId NVARCHAR(50) NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX),
    Duration INT, -- in hours or days
    Status NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NOT NULL,
    INDEX IX_Programs_TenantId (TenantId)
);

CREATE TABLE Sessions (
    Id INT PRIMARY KEY IDENTITY,
    TenantId NVARCHAR(50) NOT NULL,
    ProgramId INT NOT NULL,
    InstructorId NVARCHAR(450),
    ScheduledDate DATETIME2 NOT NULL,
    Duration INT NOT NULL, -- in minutes
    Location NVARCHAR(200),
    Status NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NOT NULL,
    FOREIGN KEY (ProgramId) REFERENCES Programs(Id),
    FOREIGN KEY (InstructorId) REFERENCES AspNetUsers(Id),
    INDEX IX_Sessions_TenantId (TenantId)
);

CREATE TABLE Enrollments (
    Id INT PRIMARY KEY IDENTITY,
    TenantId NVARCHAR(50) NOT NULL,
    ParticipantId INT NOT NULL,
    ProgramId INT NOT NULL,
    EnrollmentDate DATETIME2 NOT NULL,
    CompletionDate DATETIME2,
    Status NVARCHAR(50) NOT NULL,
    Progress DECIMAL(5,2), -- percentage
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NOT NULL,
    FOREIGN KEY (ParticipantId) REFERENCES Participants(Id),
    FOREIGN KEY (ProgramId) REFERENCES Programs(Id),
    INDEX IX_Enrollments_TenantId (TenantId)
);

-- Audit Log for security
CREATE TABLE AuditLog (
    Id BIGINT PRIMARY KEY IDENTITY,
    UserId NVARCHAR(450),
    TenantId NVARCHAR(50),
    Action NVARCHAR(100) NOT NULL,
    EntityType NVARCHAR(100),
    EntityId NVARCHAR(100),
    Timestamp DATETIME2 NOT NULL,
    Success BIT NOT NULL,
    Details NVARCHAR(MAX),
    INDEX IX_AuditLog_Timestamp (Timestamp),
    INDEX IX_AuditLog_UserId (UserId)
);
```

### Entity Framework Models

```csharp
public class UserProfile : ITenantEntity
{
    public string UserId { get; set; }
    public string ProfessionId { get; set; }
    public string TenantId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    public ApplicationUser User { get; set; }
    public TrainingProfession Profession { get; set; }
}

public class ApplicationUser : IdentityUser
{
    public UserProfile Profile { get; set; }
}

public class Participant : ITenantEntity
{
    public int Id { get; set; }
    public string TenantId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
    public DateTime EnrollmentDate { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    public ICollection<Enrollment> Enrollments { get; set; }
}

public class Program : ITenantEntity
{
    public int Id { get; set; }
    public string TenantId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public int? Duration { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    public ICollection<Session> Sessions { get; set; }
    public ICollection<Enrollment> Enrollments { get; set; }
}
```

### Tenant Filter Implementation

```csharp
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly ITenantContextService _tenantContext;
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        // Apply global query filter for tenant isolation
        builder.Entity<Participant>()
            .HasQueryFilter(p => p.TenantId == _tenantContext.GetCurrentTenantIdAsync().Result);
            
        builder.Entity<Program>()
            .HasQueryFilter(p => p.TenantId == _tenantContext.GetCurrentTenantIdAsync().Result);
            
        builder.Entity<Session>()
            .HasQueryFilter(s => s.TenantId == _tenantContext.GetCurrentTenantIdAsync().Result);
            
        builder.Entity<Enrollment>()
            .HasQueryFilter(e => e.TenantId == _tenantContext.GetCurrentTenantIdAsync().Result);
    }
    
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Automatically set TenantId on new entities
        var tenantId = _tenantContext.GetCurrentTenantIdAsync().Result;
        
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.TenantId = tenantId;
            }
        }
        
        return base.SaveChangesAsync(cancellationToken);
    }
}
```

## Correctness Properties


*A property is a characteristic or behavior that should hold true across all valid executions of a system—essentially, a formal statement about what the system should do. Properties serve as the bridge between human-readable specifications and machine-verifiable correctness guarantees.*

### Authentication and Session Properties

**Property 1: Valid credentials produce authenticated session**
*For any* valid user credentials (email and password), authentication should succeed and return a valid session token that can be used for subsequent requests.
**Validates: Requirements 1.3, 1.6**

**Property 2: Invalid credentials are rejected with errors**
*For any* invalid credentials (wrong password, non-existent email, malformed input), authentication should fail and return descriptive error messages without creating a session.
**Validates: Requirements 1.4**

**Property 3: Password complexity enforcement**
*For any* password that violates complexity rules (less than 8 characters, missing uppercase, missing lowercase, missing number, or missing special character), registration should be rejected with a specific error indicating which rule was violated.
**Validates: Requirements 1.7**

**Property 4: User registration round-trip**
*For any* valid registration request, after successful registration, the user should exist in the database with securely hashed credentials and be able to authenticate immediately.
**Validates: Requirements 1.5**

**Property 5: Session token uniqueness**
*For any* two successful authentication attempts (even for the same user), the generated session tokens should be unique.
**Validates: Requirements 8.1**

**Property 6: Session expiration and invalidation**
*For any* session token, after 30 minutes of inactivity or explicit logout, the token should be invalid and subsequent requests using it should be rejected.
**Validates: Requirements 8.2, 8.4**

**Property 7: Expired session redirect**
*For any* expired session token, requests to protected endpoints should result in redirect to login page.
**Validates: Requirements 8.3**

### Profession Selection Properties

**Property 8: Profession selection round-trip**
*For any* user and any valid training profession selection, after storing the selection, retrieving the user's profile should return the same profession.
**Validates: Requirements 2.3**

**Property 9: New users require profession selection**
*For any* newly registered or first-time login user without a profession selection, access to protected application routes should be blocked until profession is selected.
**Validates: Requirements 2.1, 2.4**

**Property 10: Returning users skip profession prompt**
*For any* user who has already selected a training profession, subsequent logins should not prompt for profession selection and should grant immediate access.
**Validates: Requirements 2.5**

### Database Schema Consistency Properties

**Property 11: Schema uniformity across professions**
*For any* two different training professions, data operations (create, read, update, delete) should use identical table structures and column names.
**Validates: Requirements 3.1, 3.3**

### Gemini API Integration Properties

**Property 12: Profession context in API requests**
*For any* UI generation request, the request sent to Gemini API should include the user's training profession as context.
**Validates: Requirements 4.2**

**Property 13: API response parsing**
*For any* valid Gemini API response, the system should successfully parse and extract UI definition data without errors.
**Validates: Requirements 4.3**

**Property 14: API failure fallback**
*For any* Gemini API request that fails (timeout, error response, or unavailability), the system should return default or cached UI templates without blocking user access.
**Validates: Requirements 4.4, 10.1**

**Property 15: API response caching**
*For any* successful Gemini API response, subsequent requests for the same profession and component type should use the cached response without making additional API calls.
**Validates: Requirements 4.5, 9.1, 9.2**

**Property 16: Rate limiting enforcement**
*For any* sequence of Gemini API requests exceeding the configured rate limit, excess requests should be throttled or queued to stay within quota.
**Validates: Requirements 4.6**

**Property 17: Retry with exponential backoff**
*For any* failed Gemini API request, the system should retry up to 3 times with exponentially increasing delays (1s, 2s, 4s) before falling back to default UI.
**Validates: Requirements 10.4**

### UI Generation Properties

**Property 18: Profession-tailored UI generation**
*For any* user with a selected training profession, the generated UI should include profession-specific terminology, workflow elements, and navigation items that differ from other professions.
**Validates: Requirements 5.1, 5.2, 5.3, 5.4**

**Property 19: Data operation consistency across UI variations**
*For any* two different profession-specific UIs, the underlying data operations (CRUD on participants, programs, sessions) should produce identical database effects.
**Validates: Requirements 5.5**

**Property 20: Responsive UI generation**
*For any* generated UI definition, it should include responsive design elements (viewport meta tags, flexible layouts, media queries) that work on both desktop and mobile devices.
**Validates: Requirements 5.6**

**Property 21: Profession-relevant features inclusion**
*For any* training profession, the generated UI should include features relevant to that profession's industry practices (e.g., "License Tracking" for Driving School, "Certification Paths" for Microsoft Certificate Trainer).
**Validates: Requirements 6.1**

**Property 22: Contextual help text generation**
*For any* UI field or component, the generated help text and tooltips should be contextually appropriate for the user's training profession.
**Validates: Requirements 6.2**

**Property 23: Profession-specific form fields**
*For any* training profession, the suggested form fields should align with common industry practices for that profession.
**Validates: Requirements 6.3**

**Property 24: Profession-appropriate metrics**
*For any* training profession, generated reports and analytics should use metrics and KPIs relevant to that profession's domain.
**Validates: Requirements 6.4**

### Multi-Tenant Data Isolation Properties

**Property 25: Tenant-filtered data access**
*For any* user query for data (participants, programs, sessions, enrollments), the results should only include records where the TenantId matches the user's training profession tenant.
**Validates: Requirements 7.1, 7.3**

**Property 26: Cross-tenant access prevention**
*For any* attempt to access data with a TenantId different from the user's tenant, the system should deny access and return an empty result set or error.
**Validates: Requirements 7.2**

**Property 27: Automatic tenant assignment**
*For any* new record created by a user, the record should automatically have its TenantId set to match the user's training profession tenant.
**Validates: Requirements 7.4**

**Property 28: Cross-tenant access audit logging**
*For any* attempt to access data from a different tenant (whether successful or blocked), the system should create an audit log entry with user ID, tenant ID, and access result.
**Validates: Requirements 7.5**

### Cache Management Properties

**Property 29: Cache invalidation on configuration change**
*For any* change to profession-specific metadata or configuration, all cached UI components for that profession should be invalidated and regenerated on next request.
**Validates: Requirements 9.3**

**Property 30: UI load performance**
*For any* initial page load request, the UI should be delivered and rendered within 2 seconds under standard broadband conditions (5 Mbps+).
**Validates: Requirements 9.4**

**Property 31: Lazy loading of secondary components**
*For any* page with secondary UI components, the initial render should complete before secondary components are loaded, improving perceived performance.
**Validates: Requirements 9.5**

### Error Handling and Resilience Properties

**Property 32: Fallback UI notification**
*For any* situation where fallback UI is used (due to API failure), the user should see a notification indicating limited functionality is available.
**Validates: Requirements 10.2**

**Property 33: API failure logging**
*For any* Gemini API failure (timeout, error, unavailability), the system should create a log entry with timestamp, error details, and request context.
**Validates: Requirements 10.3**

**Property 34: Data operations in fallback mode**
*For any* CRUD operation on core entities (participants, programs, sessions, enrollments), the operation should succeed regardless of whether the UI is generated by Gemini API or using fallback templates.
**Validates: Requirements 10.5**

## Error Handling

### Authentication Errors

**Invalid Credentials**:
- Return 401 Unauthorized with specific error message
- Log failed attempt with user identifier (email) and timestamp
- Implement rate limiting to prevent brute force attacks (5 attempts per 15 minutes)

**Password Complexity Violations**:
- Return 400 Bad Request with detailed validation errors
- Specify which complexity requirement was not met
- Do not create user account

**Duplicate Registration**:
- Return 409 Conflict if email already exists
- Do not expose whether email exists (security consideration)
- Suggest password reset flow

### Gemini API Errors

**Timeout (>5 seconds)**:
- Cancel request and use cached/fallback UI
- Log timeout event
- Increment circuit breaker failure count

**Rate Limit Exceeded**:
- Queue request for later processing
- Serve cached UI if available
- Return fallback UI if no cache exists

**Invalid Response Format**:
- Log parsing error with response sample
- Use fallback UI
- Alert monitoring system

**API Key Invalid**:
- Log critical error
- Use fallback UI for all requests
- Alert system administrators immediately

### Tenant Isolation Errors

**Missing Tenant Context**:
- Return 403 Forbidden
- Log security event
- Require re-authentication

**Cross-Tenant Access Attempt**:
- Deny access silently (return empty results)
- Log security violation with full context
- Alert security monitoring system

**Tenant ID Mismatch**:
- Reject operation with 403 Forbidden
- Audit log the attempt
- Do not expose tenant information in error message

### Cache Errors

**Cache Unavailable**:
- Fall back to direct Gemini API calls
- Log cache failure
- Continue operation without caching

**Cache Corruption**:
- Invalidate corrupted entry
- Regenerate UI from Gemini API
- Log corruption event

### Database Errors

**Connection Failure**:
- Retry up to 3 times with exponential backoff
- Return 503 Service Unavailable if all retries fail
- Log database connectivity issue

**Constraint Violation**:
- Return 400 Bad Request with user-friendly message
- Log violation details
- Do not expose database schema in error message

**Deadlock**:
- Automatically retry transaction
- If retry fails, return 409 Conflict
- Log deadlock occurrence for optimization

## Testing Strategy

### Unit Testing

Unit tests focus on specific examples, edge cases, and error conditions for individual components:

**Authentication Service Tests**:
- Test specific password complexity violations (missing uppercase, too short, etc.)
- Test duplicate email registration
- Test rate limiting after 5 failed attempts
- Test session token format and structure
- Test logout invalidates specific token

**Profession Service Tests**:
- Test retrieval of specific profession by ID
- Test profession list contains exactly 8 expected professions
- Test invalid profession ID rejection
- Test profession metadata retrieval

**UI Generation Service Tests**:
- Test cache key generation format
- Test fallback UI structure for specific profession
- Test UI definition serialization/deserialization
- Test specific component types (dashboard, form, list)

**Gemini Client Tests**:
- Test API request format with specific profession
- Test timeout handling after 5 seconds
- Test retry logic with mocked failures
- Test circuit breaker state transitions
- Test rate limiter with specific request patterns

**Tenant Context Service Tests**:
- Test tenant resolution from specific user
- Test query filter application on specific entity
- Test audit log creation for specific access attempt

**Database Tests**:
- Test schema contains expected tables
- Test schema uses generic field names (Participant, not Student)
- Test no profession-specific tables exist
- Test tenant filter prevents cross-tenant queries

### Property-Based Testing

Property-based tests verify universal properties across all inputs using a PBT library (e.g., FsCheck for .NET, Hypothesis for Python):

**Configuration**: Each property test should run minimum 100 iterations with randomized inputs.

**Test Tagging**: Each test must include a comment referencing the design property:
```csharp
// Feature: auth-dynamic-ui, Property 1: Valid credentials produce authenticated session
[Property(Arbitrary = new[] { typeof(ValidUserGenerator) })]
public Property ValidCredentialsProduceAuthenticatedSession()
{
    // Test implementation
}
```

**Property Test Coverage**:

1. **Property 1**: Generate random valid users, authenticate, verify token validity
2. **Property 2**: Generate random invalid credentials, verify rejection with errors
3. **Property 3**: Generate passwords violating each complexity rule, verify rejection
4. **Property 4**: Generate random registration data, verify round-trip (register → authenticate)
5. **Property 5**: Generate multiple authentication attempts, verify token uniqueness
6. **Property 6**: Generate sessions, advance time 30+ minutes, verify expiration
7. **Property 7**: Generate expired tokens, verify redirect behavior
8. **Property 8**: Generate random profession selections, verify round-trip (set → get)
9. **Property 9**: Generate new users without profession, verify access blocked
10. **Property 10**: Generate users with profession, verify no prompt on login
11. **Property 11**: Generate data operations for different professions, verify same schema
12. **Property 12**: Generate UI requests, verify profession in API payload
13. **Property 13**: Generate valid Gemini responses, verify parsing succeeds
14. **Property 14**: Generate API failures, verify fallback UI returned
15. **Property 15**: Generate repeated UI requests, verify cache usage (no duplicate API calls)
16. **Property 16**: Generate excessive API requests, verify rate limiting
17. **Property 17**: Generate API failures, verify retry with exponential backoff
18. **Property 18**: Generate UI for different professions, verify terminology differs
19. **Property 19**: Generate CRUD operations across profession UIs, verify identical DB effects
20. **Property 20**: Generate UI definitions, verify responsive elements present
21. **Property 21**: Generate UI for each profession, verify relevant features included
22. **Property 22**: Generate UI fields, verify help text is profession-appropriate
23. **Property 23**: Generate form suggestions for professions, verify industry alignment
24. **Property 24**: Generate reports for professions, verify appropriate metrics
25. **Property 25**: Generate data queries, verify tenant filtering applied
26. **Property 26**: Generate cross-tenant access attempts, verify denial
27. **Property 27**: Generate new records, verify automatic tenant assignment
28. **Property 28**: Generate cross-tenant attempts, verify audit logging
29. **Property 29**: Generate config changes, verify cache invalidation
30. **Property 30**: Generate page load requests, verify <2 second load time
31. **Property 31**: Generate pages with secondary components, verify lazy loading
32. **Property 32**: Generate fallback scenarios, verify user notification
33. **Property 33**: Generate API failures, verify logging
34. **Property 34**: Generate CRUD operations in fallback mode, verify success

**Custom Generators**:

The property tests require custom generators for domain objects:

```csharp
public class ValidUserGenerator : Arbitrary<UserCredentials>
{
    public override Gen<UserCredentials> Generator =>
        from email in Arb.Generate<NonEmptyString>().Select(s => $"{s.Get}@example.com")
        from password in Gen.Elements(
            "ValidPass1!",
            "SecureP@ss2",
            "MyP@ssw0rd"
        )
        select new UserCredentials(email, password);
}

public class InvalidPasswordGenerator : Arbitrary<string>
{
    public override Gen<string> Generator =>
        Gen.OneOf(
            Gen.Constant("short"),           // Too short
            Gen.Constant("nouppercase1!"),   // No uppercase
            Gen.Constant("NOLOWERCASE1!"),   // No lowercase
            Gen.Constant("NoNumbers!"),      // No numbers
            Gen.Constant("NoSpecial1")       // No special chars
        );
}

public class TrainingProfessionGenerator : Arbitrary<string>
{
    public override Gen<string> Generator =>
        Gen.Elements(
            "driving-school",
            "lecturer",
            "microsoft-cert-trainer",
            "flight-school",
            "culinary-arts",
            "healthcare-training",
            "it-bootcamp",
            "language-school"
        );
}
```

### Integration Testing

Integration tests verify end-to-end flows:

- Complete registration → profession selection → authentication → UI generation flow
- Authentication → data access → tenant filtering flow
- Gemini API integration → caching → fallback flow
- Session creation → expiration → re-authentication flow

### Performance Testing

- Load test: 100 concurrent users authenticating
- UI generation latency: measure p50, p95, p99
- Cache hit rate: target >80% for UI requests
- Database query performance: all queries <100ms

### Security Testing

- Penetration testing for authentication bypass
- SQL injection testing on all inputs
- Cross-tenant access testing
- CSRF protection verification
- Session hijacking prevention testing
