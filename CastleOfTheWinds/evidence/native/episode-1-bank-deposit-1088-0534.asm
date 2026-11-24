; Original CASTLE1.EXE SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
; NE segment18 (1088), routine0534..059b, objdump -mi8086.
; Raw far-segment words are relocation-chain links, not resolved selectors.
; Verified NE relocations:054a kind2/internal target12 (1058),0586 target14 (1068).
; Thus0547 calls1058:1700,0583 calls1068:044a. No game execution or capture.
00000534 <.data+0x534>:
     534:	1e                   	push   %ds
     535:	58                   	pop    %ax
     536:	90                   	nop
     537:	45                   	inc    %bp
     538:	55                   	push   %bp
     539:	8b ec                	mov    %sp,%bp
     53b:	1e                   	push   %ds
     53c:	8e d8                	mov    %ax,%ds
     53e:	83 ec 08             	sub    $0x8,%sp
     541:	57                   	push   %di
     542:	56                   	push   %si
     543:	8b 7e 06             	mov    0x6(%bp),%di
     546:	57                   	push   %di
     547:	9a 00 17 39 00       	lcall  $0x39,$0x1700
     54c:	01 06 62 4c          	add    %ax,0x4c62
     550:	11 16 64 4c          	adc    %dx,0x4c64
     554:	2b f6                	sub    %si,%si
     556:	8b 1d                	mov    (%di),%bx
     558:	8b 58 2b             	mov    0x2b(%bx,%si),%bx
     55b:	8b 1f                	mov    (%bx),%bx
     55d:	8b 47 12             	mov    0x12(%bx),%ax
     560:	8b 57 14             	mov    0x14(%bx),%dx
     563:	89 46 fa             	mov    %ax,-0x6(%bp)
     566:	89 56 fc             	mov    %dx,-0x4(%bp)
     569:	2b c0                	sub    %ax,%ax
     56b:	89 47 14             	mov    %ax,0x14(%bx)
     56e:	89 47 12             	mov    %ax,0x12(%bx)
     571:	57                   	push   %di
     572:	ff 76 fc             	push   -0x4(%bp)
     575:	ff 76 fa             	push   -0x6(%bp)
     578:	ff 76 fc             	push   -0x4(%bp)
     57b:	ff 76 fa             	push   -0x6(%bp)
     57e:	50                   	push   %ax
     57f:	8d 46 f8             	lea    -0x8(%bp),%ax
     582:	50                   	push   %ax
     583:	9a 4a 04 d4 01       	lcall  $0x1d4,$0x44a
     588:	83 c6 05             	add    $0x5,%si
     58b:	83 fe 14             	cmp    $0x14,%si
     58e:	7c c6                	jl     0x556
     590:	5e                   	pop    %si
     591:	5f                   	pop    %di
     592:	4d                   	dec    %bp
     593:	4d                   	dec    %bp
     594:	8b e5                	mov    %bp,%sp
     596:	1f                   	pop    %ds
     597:	5d                   	pop    %bp
     598:	4d                   	dec    %bp
     599:	ca 02 00             	lret   $0x2
