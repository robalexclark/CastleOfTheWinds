# Original CASTLE1.EXE NE segment bytes; objdump i8086 syntax. Source mapping in source.json.
00001236 <.data>:
    1236:	1e                   	push   %ds
    1237:	58                   	pop    %ax
    1238:	90                   	nop
    1239:	45                   	inc    %bp
    123a:	55                   	push   %bp
    123b:	8b ec                	mov    %sp,%bp
    123d:	1e                   	push   %ds
    123e:	8e d8                	mov    %ax,%ds
    1240:	81 ec 04 01          	sub    $0x104,%sp
    1244:	56                   	push   %si
    1245:	8b 36 66 3d          	mov    0x3d66,%si
    1249:	8b 46 0c             	mov    0xc(%bp),%ax
    124c:	2d 10 01             	sub    $0x110,%ax
    124f:	74 09                	je     0x125a
    1251:	48                   	dec    %ax
    1252:	74 2a                	je     0x127e
    1254:	2b c0                	sub    %ax,%ax
    1256:	e9 88 00             	jmp    0x12e1
    1259:	90                   	nop
    125a:	56                   	push   %si
    125b:	8d 86 fe fe          	lea    -0x102(%bp),%ax
    125f:	50                   	push   %ax
    1260:	2b c9                	sub    %cx,%cx
    1262:	51                   	push   %cx
    1263:	51                   	push   %cx
    1264:	9a 08 08 62 04       	lcall  $0x462,$0x808
    1269:	ff 76 0e             	push   0xe(%bp)
    126c:	b8 e2 00             	mov    $0xe2,%ax
    126f:	50                   	push   %ax
    1270:	8d 86 fe fe          	lea    -0x102(%bp),%ax
    1274:	16                   	push   %ss
    1275:	50                   	push   %ax
    1276:	9a 39 00 00 00       	lcall  $0x0,$0x39
    127b:	eb 61                	jmp    0x12de
    127d:	90                   	nop
    127e:	8b 46 0a             	mov    0xa(%bp),%ax
    1281:	48                   	dec    %ax
    1282:	74 06                	je     0x128a
    1284:	48                   	dec    %ax
    1285:	74 4c                	je     0x12d3
    1287:	eb cb                	jmp    0x1254
    1289:	90                   	nop
    128a:	ff 76 0e             	push   0xe(%bp)
    128d:	b8 e2 00             	mov    $0xe2,%ax
    1290:	50                   	push   %ax
    1291:	8d 86 fe fe          	lea    -0x102(%bp),%ax
    1295:	16                   	push   %ss
    1296:	50                   	push   %ax
    1297:	b8 00 01             	mov    $0x100,%ax
    129a:	50                   	push   %ax
    129b:	9a ff ff 00 00       	lcall  $0x0,$0xffff
    12a0:	8b 1c                	mov    (%si),%bx
    12a2:	8b 47 06             	mov    0x6(%bx),%ax
    12a5:	89 86 fc fe          	mov    %ax,-0x104(%bp)
    12a9:	0b c0                	or     %ax,%ax
    12ab:	74 06                	je     0x12b3
    12ad:	50                   	push   %ax
    12ae:	9a ac 1f ab 0f       	lcall  $0xfab,$0x1fac
    12b3:	80 be fe fe 00       	cmpb   $0x0,-0x102(%bp)
    12b8:	74 12                	je     0x12cc
    12ba:	8d 86 fe fe          	lea    -0x102(%bp),%ax
    12be:	50                   	push   %ax
    12bf:	9a d4 51 7b 04       	lcall  $0x47b,$0x51d4
    12c4:	8b 1c                	mov    (%si),%bx
    12c6:	89 47 06             	mov    %ax,0x6(%bx)
    12c9:	eb 08                	jmp    0x12d3
    12cb:	90                   	nop
    12cc:	8b 1c                	mov    (%si),%bx
    12ce:	c7 47 06 00 00       	movw   $0x0,0x6(%bx)
    12d3:	ff 76 0e             	push   0xe(%bp)
    12d6:	2b c0                	sub    %ax,%ax
    12d8:	50                   	push   %ax
    12d9:	9a e9 0b 00 00       	lcall  $0x0,$0xbe9
    12de:	b8 01 00             	mov    $0x1,%ax
    12e1:	5e                   	pop    %si
    12e2:	4d                   	dec    %bp
    12e3:	4d                   	dec    %bp
    12e4:	8b e5                	mov    %bp,%sp
    12e6:	1f                   	pop    %ds
    12e7:	5d                   	pop    %bp
