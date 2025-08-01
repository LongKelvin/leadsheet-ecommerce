# API Endpoints Reference

Complete API reference for all microservices in the LeadSheet E-commerce platform.

## 📋 **Overview**

This document provides a comprehensive reference for all API endpoints across the microservices platform. All endpoints follow RESTful conventions and return consistent response formats.

## 🔧 **Common Response Formats**

### **Success Response**
```json
{
  "isSuccess": true,
  "data": { /* response data */ },
  "message": "Operation completed successfully",
  "timestamp": "2024-01-15T10:30:00Z"
}
```

### **Error Response**
```json
{
  "isSuccess": false,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Invalid input provided",
    "details": ["Field 'email' is required", "Field 'password' must be at least 8 characters"]
  },
  "timestamp": "2024-01-15T10:30:00Z"
}
```

### **Pagination Response**
```json
{
  "isSuccess": true,
  "data": {
    "items": [/* array of items */],
    "pagination": {
      "currentPage": 1,
      "pageSize": 20,
      "totalPages": 5,
      "totalItems": 100,
      "hasNextPage": true,
      "hasPreviousPage": false
    }
  }
}
```

## 🚪 **ApiGateway (Port: 5041/8000)**

The API Gateway routes requests to appropriate services and handles authentication.

### **Health Check**
```http
GET /health
```
**Response**: Service health status

### **Authentication Routing**
```http
POST /api/auth/login
POST /api/auth/register
POST /api/auth/refresh
```
Routes to UserService authentication endpoints.

### **File Operations Routing**
```http
POST /api/files/upload
GET /api/files/{fileId}
DELETE /api/files/{fileId}
```
Routes to FileStorageService endpoints.

## 👤 **UserService (Port: 5134/5000)**

Manages user identity, authentication, and profile operations.

### **Authentication**

#### **Login**
```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePassword123!"
}
```
**Response**:
```json
{
  "isSuccess": true,
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIs...",
    "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2g...",
    "expiresIn": 3600,
    "user": {
      "id": "01982c52-1b5b-7640-b2a3-bc85df45e9ff",
      "email": "user@example.com",
      "firstName": "John",
      "lastName": "Doe",
      "avatarUrl": "https://example.com/avatars/user.png"
    }
  }
}
```

#### **Register**
```http
POST /api/auth/register
Content-Type: application/json

{
  "email": "newuser@example.com",
  "password": "SecurePassword123!",
  "firstName": "Jane",
  "lastName": "Smith",
  "acceptTerms": true
}
```

#### **Refresh Token**
```http
POST /api/auth/refresh
Content-Type: application/json

{
  "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2g..."
}
```

#### **Logout**
```http
POST /api/auth/logout
Authorization: Bearer {token}
```

### **User Profile**

#### **Get Current User**
```http
GET /api/users/me
Authorization: Bearer {token}
```

#### **Update Profile**
```http
PUT /api/users/me
Authorization: Bearer {token}
Content-Type: application/json

{
  "firstName": "John",
  "lastName": "Doe",
  "bio": "Music composer and arranger",
  "website": "https://johndoe.music"
}
```

#### **Update Profile Image**
```http
POST /api/users/me/avatar
Authorization: Bearer {token}
Content-Type: multipart/form-data

file: [image file]
```

#### **Change Password**
```http
POST /api/users/me/change-password
Authorization: Bearer {token}
Content-Type: application/json

{
  "currentPassword": "OldPassword123!",
  "newPassword": "NewPassword123!"
}
```

### **User Management (Admin)**

#### **Get All Users**
```http
GET /api/users?page=1&pageSize=20&search=john
Authorization: Bearer {admin-token}
```

#### **Get User by ID**
```http
GET /api/users/{userId}
Authorization: Bearer {admin-token}
```

#### **Delete User**
```http
DELETE /api/users/{userId}
Authorization: Bearer {admin-token}
```

### **User Validation (Internal)**

#### **Validate User**
```http
GET /api/users/{userId}/validate
Authorization: Bearer {token}
```
Used by other services to validate user existence and permissions.

## 📁 **FileStorageService (Port: 5240/5004)**

Handles file upload, storage, and management operations.

### **File Operations**

#### **Upload File**
```http
POST /api/files/upload
Authorization: Bearer {token}
Content-Type: multipart/form-data

file: [file to upload]
userId: "01982c52-1b5b-7640-b2a3-bc85df45e9ff"
purpose: "avatar"
entityType: "user"
entityId: "01982c52-1b5b-7640-b2a3-bc85df45e9ff"
```
**Response**:
```json
{
  "isSuccess": true,
  "data": {
    "fileId": "f6g7h8i9-j0k1-2345-fgh2-456789012345",
    "objectKey": "users/01982c52-1b5b-7640-b2a3-bc85df45e9ff/avatar/f6g7h8i9-j0k1-2345-fgh2-456789012345.png",
    "fileName": "profile-image.png",
    "contentType": "image/png",
    "size": 1024000,
    "uploadedAt": "2024-01-15T10:30:00Z",
    "downloadUrl": "https://storage.example.com/leadsheet-files/users/01982c52-1b5b-7640-b2a3-bc85df45e9ff/avatar/f6g7h8i9-j0k1-2345-fgh2-456789012345.png"
  }
}
```

#### **Get File Info**
```http
GET /api/files/{fileId}
Authorization: Bearer {token}
```

#### **Download File**
```http
GET /api/files/{fileId}/download
Authorization: Bearer {token}
```
Returns file content with appropriate headers.

#### **Delete File**
```http
DELETE /api/files/{fileId}
Authorization: Bearer {token}
```

#### **Create Watermarked Copy**
```http
POST /api/files/create-watermarked
Authorization: Bearer {token}
Content-Type: application/json

{
  "sourceLeadsheetId": "550e8400-e29b-41d4-a716-446655440000",
  "buyerId": "01982c52-1b5b-7640-b2a3-bc85df45e9ff",
  "orderId": "990fc844-26d1-85f8-e15a-88aa99884444",
  "entityType": "order",
  "entityId": "990fc844-26d1-85f8-e15a-88aa99884444",
  "purpose": "delivery",
  "watermarkText": "Licensed to: john@example.com",
  "licenseType": "personal"
}
```

### **File Management**

#### **List Files by Entity**
```http
GET /api/files/entity/{entityType}/{entityId}?purpose=avatar
Authorization: Bearer {token}
```

#### **Cleanup Expired Files**
```http
POST /api/files/cleanup-expired
Authorization: Bearer {admin-token}
```

#### **Get Storage Statistics**
```http
GET /api/files/stats
Authorization: Bearer {admin-token}
```

## 🎵 **LeadService (Port: 5085/5001)**

Manages leadsheet catalog, metadata, and music-related operations.

### **Leadsheet Operations**

#### **Get All Leadsheets**
```http
GET /api/leadsheets?page=1&pageSize=20&genre=jazz&composer=parker
```
**Response**:
```json
{
  "isSuccess": true,
  "data": {
    "items": [
      {
        "id": "550e8400-e29b-41d4-a716-446655440000",
        "title": "Autumn Leaves",
        "composer": "Joseph Kosma",
        "genre": "Jazz Standard",
        "key": "Bb Major",
        "tempo": 120,
        "difficulty": "Intermediate",
        "duration": "PT4M30S",
        "price": 4.99,
        "previewUrl": "https://storage.example.com/previews/autumn-leaves.mp3",
        "thumbnailUrl": "https://storage.example.com/thumbnails/autumn-leaves.png",
        "createdAt": "2024-01-15T10:30:00Z",
        "updatedAt": "2024-01-15T10:30:00Z"
      }
    ],
    "pagination": {
      "currentPage": 1,
      "pageSize": 20,
      "totalPages": 5,
      "totalItems": 100
    }
  }
}
```

#### **Get Leadsheet by ID**
```http
GET /api/leadsheets/{leadsheetId}
```

#### **Create Leadsheet**
```http
POST /api/leadsheets
Authorization: Bearer {token}
Content-Type: multipart/form-data

title: "My New Song"
composer: "John Doe"
genre: "Jazz"
key: "C Major"
tempo: 130
difficulty: "Advanced"
price: 9.99
scoreFile: [PDF file]
audioPreview: [MP3 file]
```

#### **Update Leadsheet**
```http
PUT /api/leadsheets/{leadsheetId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "title": "Updated Song Title",
  "composer": "John Doe",
  "genre": "Jazz Fusion",
  "key": "D Minor",
  "tempo": 140,
  "difficulty": "Advanced",
  "price": 12.99
}
```

#### **Delete Leadsheet**
```http
DELETE /api/leadsheets/{leadsheetId}
Authorization: Bearer {token}
```

### **Search and Filtering**

#### **Search Leadsheets**
```http
GET /api/leadsheets/search?q=autumn&genre=jazz&key=Bb&difficulty=intermediate
```

#### **Get by Genre**
```http
GET /api/leadsheets/genre/{genre}?page=1&pageSize=20
```

#### **Get by Composer**
```http
GET /api/leadsheets/composer/{composer}?page=1&pageSize=20
```

### **User Leadsheets**

#### **Get User's Leadsheets**
```http
GET /api/leadsheets/user/{userId}
Authorization: Bearer {token}
```

#### **Get Purchased Leadsheets**
```http
GET /api/leadsheets/purchased
Authorization: Bearer {token}
```

## 💳 **PaymentService (Port: 5141/5002)**

Handles payment processing, subscriptions, and financial transactions.

### **Payment Operations**

#### **Create Payment Intent**
```http
POST /api/payments/create-intent
Authorization: Bearer {token}
Content-Type: application/json

{
  "amount": 999,
  "currency": "USD",
  "description": "Purchase of Autumn Leaves leadsheet",
  "items": [
    {
      "leadsheetId": "550e8400-e29b-41d4-a716-446655440000",
      "quantity": 1,
      "price": 999
    }
  ],
  "licenseType": "personal"
}
```
**Response**:
```json
{
  "isSuccess": true,
  "data": {
    "paymentIntentId": "pi_1234567890",
    "clientSecret": "pi_1234567890_secret_xyz",
    "amount": 999,
    "currency": "USD",
    "status": "requires_payment_method"
  }
}
```

#### **Confirm Payment**
```http
POST /api/payments/{paymentIntentId}/confirm
Authorization: Bearer {token}
Content-Type: application/json

{
  "paymentMethodId": "pm_1234567890"
}
```

#### **Get Payment History**
```http
GET /api/payments/history?page=1&pageSize=20
Authorization: Bearer {token}
```

### **Subscription Management**

#### **Create Subscription**
```http
POST /api/subscriptions
Authorization: Bearer {token}
Content-Type: application/json

{
  "planId": "premium_monthly",
  "paymentMethodId": "pm_1234567890"
}
```

#### **Get Current Subscription**
```http
GET /api/subscriptions/current
Authorization: Bearer {token}
```

#### **Cancel Subscription**
```http
POST /api/subscriptions/current/cancel
Authorization: Bearer {token}
```

### **Product Management**

#### **Get Products**
```http
GET /api/products?category=leadsheet&page=1&pageSize=20
```

#### **Create Product**
```http
POST /api/products
Authorization: Bearer {admin-token}
Content-Type: application/json

{
  "name": "Autumn Leaves Leadsheet",
  "description": "Beautiful jazz standard in Bb Major",
  "price": 499,
  "category": "leadsheet",
  "leadsheetId": "550e8400-e29b-41d4-a716-446655440000",
  "metadata": {
    "composer": "Joseph Kosma",
    "genre": "Jazz Standard",
    "difficulty": "Intermediate"
  }
}
```

## 🛍️ **OrderService (Port: 5094/5003)**

Manages order processing, delivery, and purchase history.

### **Order Operations**

#### **Create Order**
```http
POST /api/orders
Authorization: Bearer {token}
Content-Type: application/json

{
  "items": [
    {
      "leadsheetId": "550e8400-e29b-41d4-a716-446655440000",
      "quantity": 1,
      "price": 499,
      "licenseType": "personal"
    }
  ],
  "paymentIntentId": "pi_1234567890",
  "shippingAddress": {
    "name": "John Doe",
    "email": "john@example.com",
    "address": "123 Music Street",
    "city": "New York",
    "state": "NY",
    "zipCode": "10001",
    "country": "US"
  }
}
```
**Response**:
```json
{
  "isSuccess": true,
  "data": {
    "orderId": "990fc844-26d1-85f8-e15a-88aa99884444",
    "orderNumber": "ORDER-2024-001234",
    "status": "processing",
    "totalAmount": 499,
    "items": [
      {
        "leadsheetId": "550e8400-e29b-41d4-a716-446655440000",
        "title": "Autumn Leaves",
        "quantity": 1,
        "price": 499,
        "licenseType": "personal"
      }
    ],
    "createdAt": "2024-01-15T10:30:00Z",
    "estimatedDelivery": "2024-01-15T11:00:00Z"
  }
}
```

#### **Get Order by ID**
```http
GET /api/orders/{orderId}
Authorization: Bearer {token}
```

#### **Get User Orders**
```http
GET /api/orders?page=1&pageSize=20&status=completed
Authorization: Bearer {token}
```

#### **Update Order Status**
```http
PUT /api/orders/{orderId}/status
Authorization: Bearer {admin-token}
Content-Type: application/json

{
  "status": "delivered",
  "notes": "All files delivered successfully"
}
```

### **Order Delivery**

#### **Get Delivery Files**
```http
GET /api/orders/{orderId}/delivery
Authorization: Bearer {token}
```
**Response**:
```json
{
  "isSuccess": true,
  "data": {
    "orderId": "990fc844-26d1-85f8-e15a-88aa99884444",
    "deliveryFiles": [
      {
        "leadsheetId": "550e8400-e29b-41d4-a716-446655440000",
        "title": "Autumn Leaves",
        "fileId": "g7h8i9j0-k1l2-3456-ghi3-567890123456",
        "downloadUrl": "https://storage.example.com/orders/990fc844-26d1-85f8-e15a-88aa99884444/delivery/550e8400-e29b-41d4-a716-446655440000/g7h8i9j0-k1l2-3456-ghi3-567890123456.pdf",
        "expiresAt": "2024-01-22T10:30:00Z"
      }
    ],
    "deliveredAt": "2024-01-15T10:45:00Z"
  }
}
```

#### **Download Delivery File**
```http
GET /api/orders/{orderId}/delivery/{leadsheetId}/download
Authorization: Bearer {token}
```

#### **Resend Delivery Email**
```http
POST /api/orders/{orderId}/resend-delivery
Authorization: Bearer {token}
```

### **Order Analytics (Admin)**

#### **Get Order Statistics**
```http
GET /api/orders/analytics/stats?from=2024-01-01&to=2024-01-31
Authorization: Bearer {admin-token}
```

#### **Get Revenue Report**
```http
GET /api/orders/analytics/revenue?period=monthly&year=2024
Authorization: Bearer {admin-token}
```

## 🔒 **Authentication Headers**

All protected endpoints require authentication via JWT Bearer token:

```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### **Token Claims Structure**
```json
{
  "sub": "01982c52-1b5b-7640-b2a3-bc85df45e9ff",
  "email": "user@example.com",
  "role": "user",
  "iat": 1642248030,
  "exp": 1642251630,
  "iss": "LeadSheetEcommerce",
  "aud": "LeadSheetEcommerce"
}
```

## 📊 **Rate Limiting**

API endpoints are rate-limited to prevent abuse:

- **General APIs**: 100 requests per minute per IP
- **File Upload**: 10 uploads per minute per user
- **Authentication**: 5 failed attempts per 15 minutes per IP
- **Admin APIs**: 200 requests per minute per user

Rate limit headers:
```http
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 95
X-RateLimit-Reset: 1642248090
```

## 🚨 **Error Codes**

### **Common HTTP Status Codes**

| Code | Description | Usage |
|------|-------------|-------|
| 200 | OK | Successful GET requests |
| 201 | Created | Successful POST requests |
| 204 | No Content | Successful DELETE requests |
| 400 | Bad Request | Invalid request data |
| 401 | Unauthorized | Missing or invalid authentication |
| 403 | Forbidden | Insufficient permissions |
| 404 | Not Found | Resource not found |
| 409 | Conflict | Resource already exists |
| 422 | Unprocessable Entity | Validation errors |
| 429 | Too Many Requests | Rate limit exceeded |
| 500 | Internal Server Error | Server error |

### **Application Error Codes**

| Code | Description |
|------|-------------|
| `VALIDATION_ERROR` | Input validation failed |
| `USER_NOT_FOUND` | User does not exist |
| `INVALID_CREDENTIALS` | Login credentials are incorrect |
| `TOKEN_EXPIRED` | JWT token has expired |
| `INSUFFICIENT_PERMISSIONS` | User lacks required permissions |
| `FILE_NOT_FOUND` | Requested file does not exist |
| `FILE_TOO_LARGE` | File exceeds size limit |
| `INVALID_FILE_TYPE` | File type not supported |
| `PAYMENT_FAILED` | Payment processing failed |
| `ORDER_NOT_FOUND` | Order does not exist |
| `LEADSHEET_NOT_FOUND` | Leadsheet does not exist |
| `SERVICE_UNAVAILABLE` | External service is unavailable |

## 🧪 **Testing Endpoints**

### **Postman Collection**

A comprehensive Postman collection is available at:
```
docs/api/LeadSheetEcommerce.postman_collection.json
```

### **Environment Variables**
```json
{
  "base_url": "https://localhost:5041",
  "auth_token": "{{login_response.data.accessToken}}",
  "user_id": "{{login_response.data.user.id}}"
}
```

### **Health Check Endpoints**

Each service provides health check endpoints:

```http
GET /health
GET /health/ready
GET /health/live
```

## 🔗 **Related Documentation**

- [Cross-Service Communication](../integration/Cross-Service-Communication.md) - HTTP client patterns
- [Event-Driven Architecture](../integration/Event-Driven-Architecture.md) - Async messaging
- [FileStorageService Integration](../services/FileStorageService/Integration-Guide.md) - File operation patterns
