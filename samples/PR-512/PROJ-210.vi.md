# PROJ-210 · Phân quyền RBAC theo tầng chức năng và phòng ban

[English](PROJ-210.md)

> Ticket mẫu cho ví dụ PR-512 (không phải ticket thật). Dùng với `check --ticket` để tool đối chiếu AC/BR.

## Acceptance criteria
- AC-1: Người dùng không có permission của endpoint nhận 403.
- AC-2: Người dùng chỉ thấy order của tenant được giao.
- AC-3: Người dùng được giao nhiều tenant thấy dữ liệu của tất cả các tenant đó.
- AC-4: Đổi role có hiệu lực ngay, không cần đăng nhập lại.

## Business rules
- BR-1: Role Admin có mọi permission.

## Docs liên quan
- AUTH-01 §4
