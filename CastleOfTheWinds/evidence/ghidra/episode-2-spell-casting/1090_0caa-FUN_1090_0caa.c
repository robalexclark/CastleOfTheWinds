// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:0caa; signature and types are provisional.
// Calls: [FUN_1088_22b6, FUN_1088_17ac, FUN_1090_13fe, USER::SETCURSOR, USER::INVALIDATERECT, FUN_1088_1a2e]
// Callers: [FUN_1090_0332]

void __stdcall16far FUN_1090_0caa(int param_1,int param_2)

{
  char *pcVar1;
  undefined2 uVar2;
  int iVar3;
  int iVar4;
  undefined2 uVar5;
  int local_10;
  int local_e;
  int local_c;
  int local_8;
  
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  uVar5 = 0x32f0;
  SETCURSOR();
  FUN_1090_13fe(0,&param_1,&param_2);
  if ((*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf3) & 0x20) == 0) {
    local_10 = ((param_2 + 2U) - DAT_10d8_0388 & -(uint)(param_2 + 2U < DAT_10d8_0388)) +
               DAT_10d8_0388;
    iVar3 = ((param_1 + 2U) - DAT_10d8_038a & -(uint)(param_1 + 2U < DAT_10d8_038a)) + DAT_10d8_038a
    ;
    if (param_1 == 0) {
      local_e = 0;
    }
    else {
      local_e = param_1 + -1;
    }
    if (param_2 == 0) {
      iVar4 = 0;
    }
    else {
      iVar4 = param_2 + -1;
    }
    if (iVar4 < local_10) {
      local_c = iVar4 << 6;
      local_10 = local_10 - iVar4;
      do {
        if (local_e < iVar3) {
          pcVar1 = (char *)((local_c + local_e) * 3 + 0xcf2);
          local_8 = iVar3 - local_e;
          do {
            if (*pcVar1 == '\x01') {
              uVar2 = CONCAT11((char)((uint)*(undefined2 *)pcVar1 >> 8),2);
LAB_1090_0def:
              *(undefined2 *)pcVar1 = uVar2;
            }
            else {
              if (*pcVar1 == '\n') {
                uVar2 = CONCAT11((char)((uint)*(undefined2 *)pcVar1 >> 8),0xb);
                goto LAB_1090_0def;
              }
              uVar5 = 0x1088;
              iVar4 = FUN_1088_22b6(*pcVar1);
              if (iVar4 != 0) {
                uVar2 = CONCAT11(pcVar1[1],*pcVar1 + '\x1b');
                goto LAB_1090_0def;
              }
            }
            pcVar1[1] = pcVar1[1] | 6;
            pcVar1 = pcVar1 + 3;
            local_8 = local_8 + -1;
          } while (local_8 != 0);
        }
        local_c = local_c + 0x40;
        local_10 = local_10 + -1;
      } while (local_10 != 0);
    }
  }
  else {
    uVar5 = 0x1088;
    FUN_1088_1a2e(param_1,param_2);
    if ((*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf3) & 8) != 0) {
      FUN_1088_17ac(DAT_10d8_4e23,DAT_10d8_4e22);
      uVar5 = 0x32f0;
      INVALIDATERECT(0x1088,0,0,0,DAT_10d8_4fc6);
    }
  }
  INVALIDATERECT(uVar5,0,0,0,DAT_10d8_4fc6);
  return;
}


