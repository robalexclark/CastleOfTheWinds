# Original CASTLE1.EXE NE7 bytes; objdump i8086 syntax. Source mapping in source.json.
00002a40 <.data>:
    2a40:	1e                   	push   %ds
    2a41:	58                   	pop    %ax
    2a42:	90                   	nop
    2a43:	45                   	inc    %bp
    2a44:	55                   	push   %bp
    2a45:	8b ec                	mov    %sp,%bp
    2a47:	1e                   	push   %ds
    2a48:	8e d8                	mov    %ax,%ds
    2a4a:	83 ec 02             	sub    $0x2,%sp
    2a4d:	57                   	push   %di
    2a4e:	56                   	push   %si
    2a4f:	8b 46 0c             	mov    0xc(%bp),%ax
    2a52:	2d 10 01             	sub    $0x110,%ax
    2a55:	74 0b                	je     0x2a62
    2a57:	48                   	dec    %ax
    2a58:	75 03                	jne    0x2a5d
    2a5a:	e9 83 00             	jmp    0x2ae0
    2a5d:	2b c0                	sub    %ax,%ax
    2a5f:	e9 81 01             	jmp    0x2be3
    2a62:	8b 76 0e             	mov    0xe(%bp),%si
    2a65:	56                   	push   %si
    2a66:	b8 e9 03             	mov    $0x3e9,%ax
    2a69:	50                   	push   %ax
    2a6a:	ff 36 6e 4c          	push   0x4c6e
    2a6e:	9a 7d 2a 00 00       	lcall  $0x0,$0x2a7d
    2a73:	56                   	push   %si
    2a74:	b8 ea 03             	mov    $0x3ea,%ax
    2a77:	50                   	push   %ax
    2a78:	ff 36 b2 00          	push   0xb2
    2a7c:	9a 8b 2a 00 00       	lcall  $0x0,$0x2a8b
    2a81:	56                   	push   %si
    2a82:	b8 eb 03             	mov    $0x3eb,%ax
    2a85:	50                   	push   %ax
    2a86:	ff 36 b2 05          	push   0x5b2
    2a8a:	9a 99 2a 00 00       	lcall  $0x0,$0x2a99
    2a8f:	56                   	push   %si
    2a90:	b8 ec 03             	mov    $0x3ec,%ax
    2a93:	50                   	push   %ax
    2a94:	ff 36 b4 00          	push   0xb4
    2a98:	9a a7 2a 00 00       	lcall  $0x0,$0x2aa7
    2a9d:	56                   	push   %si
    2a9e:	b8 ed 03             	mov    $0x3ed,%ax
    2aa1:	50                   	push   %ax
    2aa2:	ff 36 b6 00          	push   0xb6
    2aa6:	9a b5 2a 00 00       	lcall  $0x0,$0x2ab5
    2aab:	56                   	push   %si
    2aac:	b8 ee 03             	mov    $0x3ee,%ax
    2aaf:	50                   	push   %ax
    2ab0:	ff 36 5a 4c          	push   0x4c5a
    2ab4:	9a c3 2a 00 00       	lcall  $0x0,$0x2ac3
    2ab9:	56                   	push   %si
    2aba:	b8 ef 03             	mov    $0x3ef,%ax
    2abd:	50                   	push   %ax
    2abe:	ff 36 9e 00          	push   0x9e
    2ac2:	9a f8 1e 00 00       	lcall  $0x0,$0x1ef8
    2ac7:	56                   	push   %si
    2ac8:	b8 61 04             	mov    $0x461,%ax
    2acb:	50                   	push   %ax
    2acc:	b8 65 04             	mov    $0x465,%ax
    2acf:	50                   	push   %ax
    2ad0:	a1 60 4c             	mov    0x4c60,%ax
    2ad3:	05 61 04             	add    $0x461,%ax
    2ad6:	50                   	push   %ax
    2ad7:	9a 05 17 00 00       	lcall  $0x0,$0x1705
    2adc:	e9 01 01             	jmp    0x2be0
    2adf:	90                   	nop
    2ae0:	8b 56 0a             	mov    0xa(%bp),%dx
    2ae3:	8b c2                	mov    %dx,%ax
    2ae5:	48                   	dec    %ax
    2ae6:	74 14                	je     0x2afc
    2ae8:	2d 60 04             	sub    $0x460,%ax
    2aeb:	73 03                	jae    0x2af0
    2aed:	e9 6d ff             	jmp    0x2a5d
    2af0:	2d 04 00             	sub    $0x4,%ax
    2af3:	77 03                	ja     0x2af8
    2af5:	e9 e0 00             	jmp    0x2bd8
    2af8:	e9 62 ff             	jmp    0x2a5d
    2afb:	90                   	nop
    2afc:	8b 76 0e             	mov    0xe(%bp),%si
    2aff:	8b 3e 9e 00          	mov    0x9e,%di
    2b03:	56                   	push   %si
    2b04:	b8 e9 03             	mov    $0x3e9,%ax
    2b07:	50                   	push   %ax
    2b08:	b8 00 04             	mov    $0x400,%ax
    2b0b:	50                   	push   %ax
    2b0c:	2b c9                	sub    %cx,%cx
    2b0e:	51                   	push   %cx
    2b0f:	2b d2                	sub    %dx,%dx
    2b11:	52                   	push   %dx
    2b12:	52                   	push   %dx
    2b13:	9a 2c 2b 00 00       	lcall  $0x0,$0x2b2c
    2b18:	a3 6e 4c             	mov    %ax,0x4c6e
    2b1b:	56                   	push   %si
    2b1c:	b8 ea 03             	mov    $0x3ea,%ax
    2b1f:	50                   	push   %ax
    2b20:	b8 00 04             	mov    $0x400,%ax
    2b23:	50                   	push   %ax
    2b24:	2b c9                	sub    %cx,%cx
    2b26:	51                   	push   %cx
    2b27:	2b d2                	sub    %dx,%dx
    2b29:	52                   	push   %dx
    2b2a:	52                   	push   %dx
    2b2b:	9a 44 2b 00 00       	lcall  $0x0,$0x2b44
    2b30:	a3 b2 00             	mov    %ax,0xb2
    2b33:	56                   	push   %si
    2b34:	b8 eb 03             	mov    $0x3eb,%ax
    2b37:	50                   	push   %ax
    2b38:	b8 00 04             	mov    $0x400,%ax
    2b3b:	50                   	push   %ax
    2b3c:	2b c9                	sub    %cx,%cx
    2b3e:	51                   	push   %cx
    2b3f:	2b d2                	sub    %dx,%dx
    2b41:	52                   	push   %dx
    2b42:	52                   	push   %dx
    2b43:	9a 5c 2b 00 00       	lcall  $0x0,$0x2b5c
    2b48:	a3 b2 05             	mov    %ax,0x5b2
    2b4b:	56                   	push   %si
    2b4c:	b8 ec 03             	mov    $0x3ec,%ax
    2b4f:	50                   	push   %ax
    2b50:	b8 00 04             	mov    $0x400,%ax
    2b53:	50                   	push   %ax
    2b54:	2b c9                	sub    %cx,%cx
    2b56:	51                   	push   %cx
    2b57:	2b d2                	sub    %dx,%dx
    2b59:	52                   	push   %dx
    2b5a:	52                   	push   %dx
    2b5b:	9a 74 2b 00 00       	lcall  $0x0,$0x2b74
    2b60:	a3 b4 00             	mov    %ax,0xb4
    2b63:	56                   	push   %si
    2b64:	b8 ed 03             	mov    $0x3ed,%ax
    2b67:	50                   	push   %ax
    2b68:	b8 00 04             	mov    $0x400,%ax
    2b6b:	50                   	push   %ax
    2b6c:	2b c9                	sub    %cx,%cx
    2b6e:	51                   	push   %cx
    2b6f:	2b d2                	sub    %dx,%dx
    2b71:	52                   	push   %dx
    2b72:	52                   	push   %dx
    2b73:	9a 8c 2b 00 00       	lcall  $0x0,$0x2b8c
    2b78:	a3 b6 00             	mov    %ax,0xb6
    2b7b:	56                   	push   %si
    2b7c:	b8 ee 03             	mov    $0x3ee,%ax
    2b7f:	50                   	push   %ax
    2b80:	b8 00 04             	mov    $0x400,%ax
    2b83:	50                   	push   %ax
    2b84:	2b c9                	sub    %cx,%cx
    2b86:	51                   	push   %cx
    2b87:	2b d2                	sub    %dx,%dx
    2b89:	52                   	push   %dx
    2b8a:	52                   	push   %dx
    2b8b:	9a a2 2b 00 00       	lcall  $0x0,$0x2ba2
    2b90:	a3 5a 4c             	mov    %ax,0x4c5a
    2b93:	56                   	push   %si
    2b94:	b8 ef 03             	mov    $0x3ef,%ax
    2b97:	50                   	push   %ax
    2b98:	b8 00 04             	mov    $0x400,%ax
    2b9b:	50                   	push   %ax
    2b9c:	2b c0                	sub    %ax,%ax
    2b9e:	50                   	push   %ax
    2b9f:	50                   	push   %ax
    2ba0:	50                   	push   %ax
    2ba1:	9a d5 26 00 00       	lcall  $0x0,$0x26d5
    2ba6:	a3 9e 00             	mov    %ax,0x9e
    2ba9:	3b f8                	cmp    %ax,%di
    2bab:	74 20                	je     0x2bcd
    2bad:	ff 36 a8 4e          	push   0x4ea8
    2bb1:	3d 01 00             	cmp    $0x1,%ax
    2bb4:	f5                   	cmc
    2bb5:	1b c0                	sbb    %ax,%ax
    2bb7:	25 05 00             	and    $0x5,%ax
    2bba:	50                   	push   %ax
    2bbb:	9a ff ff 00 00       	lcall  $0x0,$0xffff
    2bc0:	ff 36 38 41          	push   0x4138
    2bc4:	ff 36 3a 41          	push   0x413a
    2bc8:	9a b8 1a 43 27       	lcall  $0x2743,$0x1ab8
    2bcd:	56                   	push   %si
    2bce:	2b c0                	sub    %ax,%ax
    2bd0:	50                   	push   %ax
    2bd1:	9a cb 25 00 00       	lcall  $0x0,$0x25cb
    2bd6:	eb 08                	jmp    0x2be0
    2bd8:	81 ea 61 04          	sub    $0x461,%dx
    2bdc:	89 16 60 4c          	mov    %dx,0x4c60
    2be0:	b8 01 00             	mov    $0x1,%ax
    2be3:	5e                   	pop    %si
    2be4:	5f                   	pop    %di
    2be5:	4d                   	dec    %bp
    2be6:	4d                   	dec    %bp
    2be7:	8b e5                	mov    %bp,%sp
    2be9:	1f                   	pop    %ds
    2bea:	5d                   	pop    %bp
    2beb:	4d                   	dec    %bp
    2bec:	ca 0a 00             	lret   $0xa
