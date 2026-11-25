# Original CASTLE1.EXE NE segment bytes; objdump i8086 syntax. Source mapping in source.json.
000051d4 <.data>:
    51d4:	1e                   	push   %ds
    51d5:	58                   	pop    %ax
    51d6:	90                   	nop
    51d7:	45                   	inc    %bp
    51d8:	55                   	push   %bp
    51d9:	8b ec                	mov    %sp,%bp
    51db:	1e                   	push   %ds
    51dc:	8e d8                	mov    %ax,%ds
    51de:	83 ec 08             	sub    $0x8,%sp
    51e1:	57                   	push   %di
    51e2:	56                   	push   %si
    51e3:	b8 42 00             	mov    $0x42,%ax
    51e6:	50                   	push   %ax
    51e7:	1e                   	push   %ds
    51e8:	07                   	pop    %es
    51e9:	8b 7e 06             	mov    0x6(%bp),%di
    51ec:	b9 ff ff             	mov    $0xffff,%cx
    51ef:	33 c0                	xor    %ax,%ax
    51f1:	f2 ae                	repnz scas %es:(%di),%al
    51f3:	f7 d1                	not    %cx
    51f5:	89 4e f8             	mov    %cx,-0x8(%bp)
    51f8:	51                   	push   %cx
    51f9:	9a 58 1f 64 52       	lcall  $0x5264,$0x1f58
    51fe:	89 46 fa             	mov    %ax,-0x6(%bp)
    5201:	0b c0                	or     %ax,%ax
    5203:	74 29                	je     0x522e
    5205:	50                   	push   %ax
    5206:	9a 6f 52 00 00       	lcall  $0x0,$0x526f
    520b:	89 46 fc             	mov    %ax,-0x4(%bp)
    520e:	8b 46 06             	mov    0x6(%bp),%ax
    5211:	8b 4e f8             	mov    -0x8(%bp),%cx
    5214:	8b f0                	mov    %ax,%si
    5216:	1e                   	push   %ds
    5217:	07                   	pop    %es
    5218:	8b 7e fc             	mov    -0x4(%bp),%di
    521b:	d1 e9                	shr    $1,%cx
    521d:	f3 a5                	rep movsw %ds:(%si),%es:(%di)
    521f:	13 c9                	adc    %cx,%cx
    5221:	f3 a4                	rep movsb %ds:(%si),%es:(%di)
    5223:	ff 76 fa             	push   -0x6(%bp)
    5226:	9a 92 52 00 00       	lcall  $0x0,$0x5292
    522b:	8b 46 fa             	mov    -0x6(%bp),%ax
    522e:	5e                   	pop    %si
    522f:	5f                   	pop    %di
    5230:	4d                   	dec    %bp
    5231:	4d                   	dec    %bp
    5232:	8b e5                	mov    %bp,%sp
    5234:	1f                   	pop    %ds
    5235:	5d                   	pop    %bp
    5236:	4d                   	dec    %bp
    5237:	ca 02 00             	lret   $0x2
