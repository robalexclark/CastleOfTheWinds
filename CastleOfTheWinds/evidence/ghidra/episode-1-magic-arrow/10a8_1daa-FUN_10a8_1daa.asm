10a8:1daa	1e	PUSH DS
10a8:1dab	58	POP AX
10a8:1dac	90	NOP
10a8:1dad	45	INC BP
10a8:1dae	55	PUSH BP
10a8:1daf	8bec	MOV BP,SP
10a8:1db1	1e	PUSH DS
10a8:1db2	8ed8	MOV AX,DS
10a8:1db4	83ec02	SUB SP,0x2
10a8:1db7	57	PUSH DI
10a8:1db8	56	PUSH SI
10a8:1db9	8b7624	MOV SI,word ptr [BP + 0x24]
10a8:1dbc	56	PUSH SI
10a8:1dbd	ff7620	PUSH word ptr [BP + 0x20]
10a8:1dc0	9aec00f02c	CALLF 0x2cf0:00ec
10a8:1dc5	8bf8	MOV DI,AX
10a8:1dc7	ff7622	PUSH word ptr [BP + 0x22]
10a8:1dca	ff7614	PUSH word ptr [BP + 0x14]
10a8:1dcd	ff7612	PUSH word ptr [BP + 0x12]
10a8:1dd0	ff7610	PUSH word ptr [BP + 0x10]
10a8:1dd3	ff760e	PUSH word ptr [BP + 0xe]
10a8:1dd6	56	PUSH SI
10a8:1dd7	ff761c	PUSH word ptr [BP + 0x1c]
10a8:1dda	ff761a	PUSH word ptr [BP + 0x1a]
10a8:1ddd	ff7618	PUSH word ptr [BP + 0x18]
10a8:1de0	ff7616	PUSH word ptr [BP + 0x16]
10a8:1de3	b8c600	MOV AX,0xc6
10a8:1de6	ba8800	MOV DX,0x88
10a8:1de9	52	PUSH DX
10a8:1dea	50	PUSH AX
10a8:1deb	9ae400f02c	CALLF 0x2cf0:00e4
10a8:1df0	56	PUSH SI
10a8:1df1	ff761e	PUSH word ptr [BP + 0x1e]
10a8:1df4	9aec00f02c	CALLF 0x2cf0:00ec
10a8:1df9	ff7622	PUSH word ptr [BP + 0x22]
10a8:1dfc	ff7614	PUSH word ptr [BP + 0x14]
10a8:1dff	ff7612	PUSH word ptr [BP + 0x12]
10a8:1e02	ff7610	PUSH word ptr [BP + 0x10]
10a8:1e05	ff760e	PUSH word ptr [BP + 0xe]
10a8:1e08	56	PUSH SI
10a8:1e09	ff761c	PUSH word ptr [BP + 0x1c]
10a8:1e0c	ff761a	PUSH word ptr [BP + 0x1a]
10a8:1e0f	ff7618	PUSH word ptr [BP + 0x18]
10a8:1e12	ff7616	PUSH word ptr [BP + 0x16]
10a8:1e15	b88600	MOV AX,0x86
10a8:1e18	baee00	MOV DX,0xee
10a8:1e1b	52	PUSH DX
10a8:1e1c	50	PUSH AX
10a8:1e1d	9ae400f02c	CALLF 0x2cf0:00e4
10a8:1e22	ff7626	PUSH word ptr [BP + 0x26]
10a8:1e25	ff760c	PUSH word ptr [BP + 0xc]
10a8:1e28	ff760a	PUSH word ptr [BP + 0xa]
10a8:1e2b	ff7608	PUSH word ptr [BP + 0x8]
10a8:1e2e	ff7606	PUSH word ptr [BP + 0x6]
10a8:1e31	ff7622	PUSH word ptr [BP + 0x22]
10a8:1e34	2bc0	SUB AX,AX
10a8:1e36	50	PUSH AX
10a8:1e37	50	PUSH AX
10a8:1e38	b82000	MOV AX,0x20
10a8:1e3b	bacc00	MOV DX,0xcc
10a8:1e3e	52	PUSH DX
10a8:1e3f	50	PUSH AX
10a8:1e40	9ae000f02c	CALLF 0x2cf0:00e0
10a8:1e45	0bff	OR DI,DI
10a8:1e47	7407	JZ 0x10a8:1e50
10a8:1e49	56	PUSH SI
10a8:1e4a	57	PUSH DI
10a8:1e4b	9aec00f02c	CALLF 0x2cf0:00ec
10a8:1e50	5e	POP SI
10a8:1e51	5f	POP DI
10a8:1e52	4d	DEC BP
10a8:1e53	4d	DEC BP
10a8:1e54	8be5	MOV SP,BP
10a8:1e56	1f	POP DS
10a8:1e57	5d	POP BP
10a8:1e58	4d	DEC BP
10a8:1e59	ca2200	RETF 0x22
