// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:049a; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, FUN_1010_03fe, FUN_1048_0000, USER::SENDDLGITEMMESSAGE, USER::GETDLGITEM]
// Callers: [CASTSPELLDLGPROC]

void __stdcall16far FUN_1090_049a(char param_1,undefined2 param_2)

{
  int iVar1;
  undefined2 uVar2;
  int unaff_BP;
  undefined2 *puVar3;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 auStack_109 [257];
  int local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  SENDDLGITEMMESSAGE(unaff_CS,0,0,0,0xb,0x439);
  SENDDLGITEMMESSAGE(0x32f0,0,0,0,0x405,0x439);
  local_8 = 0x20;
  local_6 = 0x558;
  puVar3 = (undefined2 *)&DAT_10d8_0558;
  do {
    if (((*(char *)((int)puVar3 + 5) == param_1) && (*(char *)(puVar3 + 2) != -1)) &&
       (*(char *)(puVar3 + 2) != -2)) {
      iVar1 = FUN_1048_0000(auStack_109 + 1,*puVar3);
      auStack_109[iVar1] = 9;
      FUN_1010_03fe((int)*(char *)(puVar3 + 2),auStack_109 + iVar1 + 1,10,param_2);
      SENDDLGITEMMESSAGE(0x1010,auStack_109 + 1,unaff_SS,0,0x401,0x439);
    }
    puVar3 = puVar3 + 6;
    local_8 = local_8 + -1;
  } while (local_8 != 0);
  SENDDLGITEMMESSAGE(0x32f0,0,0,1,0xb,0x439);
  uVar2 = GETDLGITEM(0x32f0,0x439);
  INVALIDATERECT(0x32f0,1,0,0,uVar2);
  return;
}


