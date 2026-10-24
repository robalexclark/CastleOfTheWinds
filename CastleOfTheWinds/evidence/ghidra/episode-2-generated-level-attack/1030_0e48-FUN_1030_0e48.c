// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1030:0e48; signature and types are provisional.
// Calls: [FUN_1048_4fd4, FUN_1030_00ca, FUN_1030_0298, FUN_1078_5578]
// Callers: [FUN_1078_4204, FUN_1078_4022, FUN_1078_15b0]

void __stdcall16far FUN_1030_0e48(int param_1,int param_2,int param_3,int param_4)

{
  uint uVar1;
  undefined2 uVar2;
  int iVar3;
  int unaff_BP;
  int iVar4;
  int iVar5;
  int iVar6;
  undefined2 uVar7;
  undefined1 *puVar8;
  undefined1 local_10a [256];
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar4 = 0;
  local_6 = 0;
  local_8 = 0x1a;
  uVar1 = (uint)(*(byte *)(param_3 + 1) >> 1);
  switch(uVar1) {
  case 0:
    iVar4 = 0x216;
    break;
  case 1:
    iVar4 = 0x217;
    break;
  case 2:
    iVar4 = 0x218;
    break;
  case 3:
    iVar4 = 0x231;
    iVar5 = 0x224;
    goto LAB_1030_0fd8;
  case 4:
    iVar4 = 0x219;
    break;
  case 5:
  case 6:
  case 7:
    iVar4 = 0x21a;
    break;
  case 8:
    iVar4 = 0x231;
    iVar5 = 0x2a5;
    goto LAB_1030_0fd8;
  case 9:
  case 0xe:
  case 0x23:
    iVar4 = 0x392;
    break;
  case 10:
  case 0xb:
  case 0xc:
    goto switchD_1030_0e7a_caseD_a;
  case 0xd:
    iVar4 = 0x231;
    iVar5 = 0x21b;
    goto LAB_1030_0fd8;
  case 0xf:
    iVar4 = 0x231;
    iVar5 = 0x21c;
    goto LAB_1030_0fd8;
  case 0x10:
    iVar4 = 0x231;
    iVar5 = 0x21d;
    goto LAB_1030_0fd8;
  case 0x11:
    iVar4 = 0x231;
    iVar5 = 0x21e;
    goto LAB_1030_0fd8;
  case 0x12:
    iVar4 = 0x231;
    iVar5 = 0x21f;
    goto LAB_1030_0fd8;
  case 0x13:
    iVar4 = 0;
    iVar5 = 0x220;
    goto LAB_1030_0fd8;
  case 0x14:
    iVar4 = 0x221;
    break;
  case 0x15:
    iVar4 = 0x222;
    break;
  case 0x16:
    iVar4 = 0x223;
    break;
  case 0x17:
  case 0x18:
  case 0x19:
  case 0x1a:
  case 0x1b:
    puVar8 = local_10a;
    uVar7 = 0x2d;
    uVar2 = FUN_1078_5578(0,*(undefined1 *)(param_4 + 1));
    uVar2 = FUN_1048_4fd4(0,0,0,uVar1 + 0x15b,uVar2,uVar7,puVar8);
    FUN_1030_00ca(1,uVar2);
    return;
  case 0x1c:
    iVar4 = 0x266;
    break;
  case 0x1d:
    iVar4 = 0x284;
    goto LAB_1030_0f9e;
  case 0x1e:
    iVar4 = 0x285;
    goto LAB_1030_0f9e;
  case 0x1f:
    iVar4 = 0x2af;
    break;
  case 0x20:
    iVar4 = 0x2b0;
    break;
  case 0x21:
    iVar4 = 0x2b2;
    iVar5 = 0x2b1;
    goto LAB_1030_0fd8;
  case 0x22:
    iVar4 = 0x3c4;
LAB_1030_0f9e:
    local_8 = 0xd4;
    local_6 = 0x216;
    break;
  case 0x24:
    local_a = 0;
    iVar5 = 0;
    iVar4 = 0x417;
    goto LAB_1030_0fd8;
  }
  local_a = 0;
  iVar5 = local_a;
LAB_1030_0fd8:
  if (param_2 == 1) {
    if (iVar4 != 0) {
      puVar8 = local_10a;
      iVar3 = local_8;
      uVar2 = FUN_1078_5578(0,*(undefined1 *)(param_4 + 1));
      param_1 = 0;
      iVar6 = local_6;
      param_2 = iVar4;
LAB_1030_1037:
      uVar2 = FUN_1048_4fd4(0,param_1,iVar6,param_2,uVar2,iVar3,puVar8);
      FUN_1030_00ca(1,uVar2);
    }
  }
  else if (iVar4 != 0) {
    puVar8 = local_10a;
    iVar3 = (-(uint)(param_1 == 0) & 2) + 0xd3;
    uVar2 = FUN_1078_5578(0,*(undefined1 *)(param_4 + 1));
    iVar6 = iVar4;
    goto LAB_1030_1037;
  }
  if (iVar5 != 0) {
    FUN_1030_0298(1,iVar5);
  }
switchD_1030_0e7a_caseD_a:
  return;
}


