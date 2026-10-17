// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:0caa; signature and types are provisional.
// Calls: [FUN_10a8_13fe, USER::SETCURSOR, FUN_10a0_2236, FUN_10a0_19ea, FUN_10a0_1776, USER::INVALIDATERECT]
// Callers: [FUN_10a8_0332]

void __stdcall16far FUN_10a8_0caa(int param_1,int param_2)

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
  
  DAT_10f8_4eac = DAT_10f8_3d72;
  uVar5 = 0x2cf0;
  SETCURSOR();
  FUN_10a8_13fe(0,&param_1,&param_2);
  if ((*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce3) & 0x20) == 0) {
    local_10 = ((param_2 + 2U) - DAT_10f8_0480 & -(uint)(param_2 + 2U < DAT_10f8_0480)) +
               DAT_10f8_0480;
    iVar3 = ((param_1 + 2U) - DAT_10f8_0482 & -(uint)(param_1 + 2U < DAT_10f8_0482)) + DAT_10f8_0482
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
          pcVar1 = (char *)((local_c + local_e) * 3 + 0xce2);
          local_8 = iVar3 - local_e;
          do {
            if (*pcVar1 == '\x01') {
              uVar2 = CONCAT11((char)((uint)*(undefined2 *)pcVar1 >> 8),2);
LAB_10a8_0def:
              *(undefined2 *)pcVar1 = uVar2;
            }
            else {
              if (*pcVar1 == '\n') {
                uVar2 = CONCAT11((char)((uint)*(undefined2 *)pcVar1 >> 8),0xb);
                goto LAB_10a8_0def;
              }
              uVar5 = 0x10a0;
              iVar4 = FUN_10a0_2236(*pcVar1);
              if (iVar4 != 0) {
                uVar2 = CONCAT11(pcVar1[1],*pcVar1 + '\x1b');
                goto LAB_10a8_0def;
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
    uVar5 = 0x10a0;
    FUN_10a0_19ea(param_1,param_2);
    if ((*(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce3) & 8) != 0) {
      FUN_10a0_1776(DAT_10f8_4d1d,DAT_10f8_4d1c);
      uVar5 = 0x2cf0;
      INVALIDATERECT(0x10a0,0,0,0,DAT_10f8_4eae);
    }
  }
  INVALIDATERECT(uVar5,0,0,0,DAT_10f8_4eae);
  return;
}


